using Sab39.Sabpoles.Engine.Saving;
using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every receptor and effector last output.
/// </summary>
/// <remarks>
/// Made from the connections in a body, and what lifetime learning changes. Neurons and connections that can't do anything are left out.
///
/// Every neuron reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each neuron a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly World world;

    /// <summary>
    /// Everything with a signal: what only senses first, then every effector, neurons included.
    /// </summary>
    private readonly IReceptor[] receptors;

    /// <summary>
    /// How many of <see cref="receptors"/> only sense.
    /// </summary>
    private readonly int inputCount;

    private readonly Dictionary<OrganId, int> indices;

    // One entry per connection in each, with those to the same effector next to each other, in the order effectors are in.
    private readonly ConnectionOrgan[] connections;
    private readonly int[] sources;
    private readonly float[] weights;

    // What it's trying out: random changes to each weight, on top of it, that fade away unless learning keeps them.
    private readonly float[] nudges;

    // How far learning has moved each weight since birth. The rest of how far it's moved is random. Only for watching.
    private readonly float[] learned;

    // What came along each connection in the step that's being worked out.
    private readonly NeuronInput[] signals;

    // One entry per effector, and one more: where its connections start, which is where the ones before it end.
    private readonly int[] starts;

    // One entry per receptor in each.
    private float[] activations;
    private float[] next;

    private readonly ChangeNeuron[] changeNeurons;

    public Brain(World world, SabpoleBody body)
    {
        this.world = world;

        List<IEffector> effectors = [.. body.GetOrgans<IEffector>().Where(effector => !effector.IsUseless)];
        this.receptors = [.. body.GetOrgans<IReceptor>().Where(receptor => receptor is not IEffector), .. effectors];
        this.inputCount = this.receptors.Length - effectors.Count;
        this.indices = this.receptors.Index().ToDictionary(pair => pair.Item.Id, pair => pair.Index);

        List<ConnectionOrgan> connections = [];
        this.starts = new int[effectors.Count + 1];
        foreach (var (i, effector) in effectors.Index())
        {
            connections.AddRange(effector.Children.OfType<ConnectionOrgan>().Where(connection => !connection.IsUseless));
            this.starts[i + 1] = connections.Count;
        }

        this.connections = [.. connections];
        this.sources = [.. connections.Select(connection => this.indices[connection.Source])];
        this.weights = [.. connections.Select(connection => connection.Weight.Value)];
        this.nudges = new float[this.weights.Length];
        this.learned = new float[this.weights.Length];
        this.signals = new NeuronInput[this.weights.Length];

        this.activations = new float[this.receptors.Length];
        this.next = new float[this.receptors.Length];
        this.changeNeurons = [.. effectors.OfType<ChangeNeuron>()];

        SetInput(AlwaysOnReceptor.UniqueId, 1);

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, so that what goes through one neuron gets to an effector.
        Step();
        Step();

        // It hasn't sensed anything yet, so what it senses first isn't a change.
        foreach (var neuron in this.changeNeurons) neuron.Average = null;
    }

    /// <summary>
    /// What a receptor or effector last output, from -1 to 1, or 0 if it doesn't have that.
    /// </summary>
    public float this[OrganId id] => this.indices.TryGetValue(id, out var index) ? this.activations[index] : 0;

    /// <summary>
    /// Sets what a receptor reads, for the next step to see.
    /// </summary>
    public void SetInput(OrganId id, float value) => this.activations[this.indices[id]] = value;

    /// <summary>
    /// Every connection with the weight it has now, leaving out what it's only trying out.
    /// </summary>
    public IEnumerable<(OrganId From, OrganId To, float Weight)> Connections
        => this.connections.Select((connection, i) => (connection.Source, connection.Target, this.weights[i]));

    /// <summary>
    /// One step for every neuron and other effector at once.
    /// </summary>
    public void Step()
    {
        var averageStep = float.Min(1, 1 / (this.world.FixedForNow.ChangeMemory * this.world.FixedForNow.BrainStepsPerSecond));
        foreach (var neuron in this.changeNeurons) neuron.AverageStep = averageStep;

        for (var i = 0; i < this.weights.Length; i++)
        {
            var source = this.sources[i];
            this.signals[i] = new(this.receptors[source], (this.weights[i] + this.nudges[i]) * this.activations[source]);
        }

        // What only senses holds whatever it was last set to; everything else is squashed.
        Array.Copy(this.activations, this.next, this.inputCount);
        for (var i = 0; i < this.starts.Length - 1; i++)
        {
            var incoming = this.signals.AsSpan(this.starts[i]..this.starts[i + 1]);
            var index = this.inputCount + i;

            this.next[index] = float.Tanh(this.receptors[index] is NeuronBase neuron ? neuron.Combine(incoming) : Sum(incoming));
        }

        (this.activations, this.next) = (this.next, this.activations);
    }

    private static float Sum(ReadOnlySpan<NeuronInput> inputs)
    {
        var total = 0f;
        foreach (var (_, signal) in inputs) total += signal;

        return total;
    }

    /// <summary>
    /// The running average of satisfaction, from -1 to 1. NaN before it's learned anything.
    /// </summary>
    private float satisfactionAverage = float.NaN;

    /// <summary>
    /// One brain step's worth of learning, by weight perturbation, driven by
    /// <paramref name="satisfaction"/>.
    /// </summary>
    /// <remarks>
    /// It tries out a little random change to every weight each step, all of which fade away over
    /// <see cref="FixedForNow.NudgeMemory"/>. As one fades, it's kept if things feel good, by however much they do, and
    /// if they feel bad the weight goes the other way instead. So whatever it was trying at about the time things got
    /// better is what it learns. A little of each is kept whatever happens, as random drift:
    /// <see cref="FixedForNow.KeptNudgeFraction"/>.
    ///
    /// How things feel is how much better or worse than usual they are, usual being the running average of satisfaction, so that
    /// nothing that stays the same teaches it anything.
    ///
    /// Past a connection's plasticity (see <see cref="ConnectionOrgan.Plasticity"/>), a change that
    /// would take its weight further from its birth value is damped exponentially in how far away it
    /// already is. A connection with no plasticity at all never changes.
    /// </remarks>
    /// <param name="satisfaction">How satisfied it is, from -1 to 1.</param>
    /// <param name="effectiveness">
    /// How effective learning is, from 1 down towards 0 with age. What it tries out isn't affected.
    /// </param>
    public void Learn(float satisfaction, float effectiveness)
    {
        var rules = this.world.FixedForNow;

        // There's no usual to begin with, so how things are is it.
        if (float.IsNaN(this.satisfactionAverage)) this.satisfactionAverage = satisfaction;

        var feeling = effectiveness * (satisfaction - this.satisfactionAverage);

        var blend = float.Min(1, 1 / (rules.SatisfactionMemory * rules.BrainStepsPerSecond));
        this.satisfactionAverage = float.Lerp(this.satisfactionAverage, satisfaction, blend);

        var lasting = float.Exp(-1 / (rules.NudgeMemory * rules.BrainStepsPerSecond));
        var fading = 1 - lasting;

        for (var i = 0; i < this.weights.Length; i++)
        {
            var plasticity = this.connections[i].Plasticity.Value;
            if (plasticity <= 0) continue;

            var faded = this.nudges[i] * fading;
            var kept = rules.LearningStrength * feeling * faded;
            var change = kept + (rules.KeptNudgeFraction * faded);
            this.nudges[i] = (this.nudges[i] * lasting) + (this.world.Randomness.NextGaussian() * rules.LearningNoiseSize);

            var drift = this.weights[i] - this.connections[i].Weight.Value;
            var excess = float.Abs(drift) - plasticity;
            if (excess > 0 && float.Sign(change) == float.Sign(drift))
            {
                var damping = float.Exp(-rules.DriftDampingSteepness * excess / plasticity);
                change *= damping;
                kept *= damping;
            }

            this.weights[i] += change;
            this.learned[i] += kept;
        }
    }

    /// <summary>
    /// How far its weights have been moved since birth, on average, by learning and by what it keeps of what it tries
    /// whatever happens. Between them they add up to where each weight is now, though they might be in opposite directions.
    /// </summary>
    public (float Learned, float Random) Drift
    {
        get
        {
            var (byLearning, atRandom) = (0f, 0f);
            for (var i = 0; i < this.weights.Length; i++)
            {
                byLearning += float.Abs(this.learned[i]);
                atRandom += float.Abs(this.weights[i] - this.connections[i].Weight.Value - this.learned[i]);
            }

            return (byLearning / int.Max(1, this.weights.Length), atRandom / int.Max(1, this.weights.Length));
        }
    }

    /// <summary>
    /// Has each connection pass on its birth weight moved <see cref="FixedForNow.LearnedInheritance"/> of the way to what it is now. For just
    /// before a child is conceived.
    /// </summary>
    /// <remarks>
    /// Not what it's only trying out, since that hasn't come to anything yet.
    /// </remarks>
    public void NoteWhatToPassOn()
    {
        for (var i = 0; i < this.weights.Length; i++)
        {
            this.connections[i].PassedOnChange = (this.weights[i] - this.connections[i].Weight.Value) * this.world.FixedForNow.LearnedInheritance;
        }
    }

    // Saving.

    /// <summary>
    /// What it has learned and what everything in it last output.
    /// </summary>
    internal BrainFile ToFile(float thinkingDue)
    {
        OrderedDictionary<string, NeuronStateFile> neurons = [];
        foreach (var (i, receptor) in this.receptors.Index()) neurons[receptor.Id.Value] = new(this.activations[i], (receptor as ChangeNeuron)?.Average);

        OrderedDictionary<string, ConnectionStateFile> connections = [];
        foreach (var (i, connection) in this.connections.Index()) connections[connection.Id.Value] = new(this.weights[i], this.nudges[i], this.learned[i]);

        return new(thinkingDue, neurons, connections, float.IsNaN(this.satisfactionAverage) ? null : this.satisfactionAverage);
    }

    /// <summary>
    /// Puts back what <see cref="ToFile"/> saved, for a brain made from the same body. Anything there's nothing saved for stays as it was born.
    /// </summary>
    internal void Restore(BrainFile file)
    {
        foreach (var (i, receptor) in this.receptors.Index())
        {
            if (!file.Neurons.TryGetValue(receptor.Id.Value, out var state)) continue;

            if (receptor is not AlwaysOnReceptor) this.activations[i] = state.Output;
            if (receptor is ChangeNeuron neuron) neuron.Average = state.Average;
        }

        foreach (var (i, connection) in this.connections.Index())
        {
            if (!file.Connections.TryGetValue(connection.Id.Value, out var state)) continue;

            (this.weights[i], this.nudges[i], this.learned[i]) = (state.Weight, state.Nudge, state.Learned);
        }

        this.satisfactionAverage = file.SatisfactionAverage ?? float.NaN;
    }
}
