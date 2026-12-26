using System.Collections.Frozen;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every neuron last output.
/// </summary>
/// <remarks>
/// Built from a <see cref="BrainBlueprint"/>, and the copy that lifetime learning changes.
///
/// Every neuron reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each neuron a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly World world;
    private readonly BrainBlueprint blueprint;

    private readonly FrozenDictionary<NeuronId, int> indices;

    // One entry per connection in each.
    private readonly int[] sources;
    private readonly int[] targets;

    // Whether a connection goes to a multiplying neuron from anything but what it formed after, so that it
    // changes how much gets through rather than what does.
    private readonly bool[] isGain;

    // What each neuron does with what comes into it, one entry per neuron.
    private readonly NeuronOperator[] operators;

    // The inputs something is connected to: the only ones that cost anything when they change.
    private readonly int[] usedInputs;

    private readonly float[] weights;
    private readonly float[] previousNoise;

    // How far learning has moved each weight since birth. The rest of how far it's moved is random. Only for watching.
    private readonly float[] learned;

    // One entry per neuron in each, in the order the blueprint has them, so the inputs are first.
    private float[] activations;
    private float[] next;

    // What multiplying neurons multiply by, less one.
    private readonly float[] gains;

    // The recent average of what comes into each neuron that goes by change. NaN before it's had anything.
    private readonly float[] averages;

    public Brain(World world, BrainBlueprint blueprint)
    {
        this.world = world;
        this.blueprint = blueprint;

        this.indices = blueprint.Neurons.Index().ToFrozenDictionary(pair => pair.Item, pair => pair.Index);

        this.sources = [.. blueprint.Connections.Select(connection => this.indices[connection.From])];
        this.targets = [.. blueprint.Connections.Select(connection => this.indices[connection.To])];
        this.usedInputs = [.. this.sources.Where(source => source < blueprint.InputCount).Distinct().Order()];
        this.weights = [.. blueprint.Connections.Select(connection => connection.Weight)];
        this.previousNoise = new float[this.weights.Length];
        this.learned = new float[this.weights.Length];

        this.operators = [.. blueprint.Neurons.Select(neuron => neuron.Operator)];
        this.isGain = [.. blueprint.Connections.Select(connection => IsGain(connection.From, connection.To))];

        this.activations = new float[blueprint.Neurons.Length];
        this.next = new float[blueprint.Neurons.Length];
        this.gains = new float[blueprint.Neurons.Length];
        this.averages = new float[blueprint.Neurons.Length];
        Array.Fill(this.averages, float.NaN);

        SetInput(Inputs.Fix, 1);

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, because in the starting brain everything reaches an
        // output through one hidden neuron.
        Step();
        Step();

        // It hasn't sensed anything yet, so what it senses first isn't a change.
        Array.Fill(this.averages, float.NaN);
    }

    /// <remarks>
    /// By names with no splits in them, so that a half of what it formed after counts as that too.
    /// </remarks>
    private static bool IsGain(NeuronId from, NeuronId to)
        => to.Operator is NeuronOperator.Multiply && to.FormedOn is var (main, _) && from.Unsplit != main.Unsplit;

    /// <summary>
    /// What a neuron last output, from -1 to 1, or for an input what it last read.
    /// </summary>
    public float this[NeuronId id] => this.activations[this.indices[id]];

    /// <summary>
    /// Sets what an input reads, for the next step to see.
    /// </summary>
    public void SetInput(NeuronId id, float value) => this.activations[this.indices[id]] = value;

    /// <summary>
    /// Every connection, with the weight it has now.
    /// </summary>
    public IEnumerable<(NeuronId From, NeuronId To, float Weight)> Connections
        => this.blueprint.Connections.Select((connection, i) => (connection.From, connection.To, this.weights[i]));

    /// <summary>
    /// One step for every neuron at once.
    /// </summary>
    /// <returns>
    /// How much its neurons changed, added up: how far what each outputs moved, with an input counted
    /// as if it were squashed as the rest are, and not at all if nothing's connected to it.
    /// </returns>
    public float Step()
    {
        var inputCount = this.blueprint.InputCount;
        var change = 0f;

        // What's in next is from the step before, so its inputs are what they were for that.
        foreach (var i in this.usedInputs) change += float.Abs(float.Tanh(this.activations[i]) - float.Tanh(this.next[i]));

        Array.Clear(this.next);
        Array.Clear(this.gains);
        for (var i = 0; i < this.weights.Length; i++)
        {
            var into = this.isGain[i] ? this.gains : this.next;
            into[this.targets[i]] += this.weights[i] * this.activations[this.sources[i]];
        }

        // An input holds whatever it was last set to; everything else is squashed.
        Array.Copy(this.activations, this.next, inputCount);
        for (var i = inputCount; i < this.next.Length; i++)
        {
            this.next[i] = float.Tanh(this.operators[i] switch
            {
                NeuronOperator.Multiply => this.next[i] * (1 + this.gains[i]),
                NeuronOperator.Change => FromAverage(i, this.next[i]),
                _ => this.next[i],
            });
            change += float.Abs(this.next[i] - this.activations[i]);
        }

        (this.activations, this.next) = (this.next, this.activations);

        return change;
    }

    /// <summary>
    /// How far what's coming into a neuron is from its recent average, which it then counts towards.
    /// </summary>
    private float FromAverage(int neuron, float value)
    {
        if (float.IsNaN(this.averages[neuron])) this.averages[neuron] = value;

        var difference = value - this.averages[neuron];
        this.averages[neuron] += difference * float.Min(1, 1 / (this.world.FixedForNow.ChangeMemory * this.world.FixedForNow.BrainStepsPerSecond));

        return difference;
    }

    /// <summary>
    /// The running average of satisfaction, from -1 to 1.
    /// </summary>
    public float SatisfactionAverage { get; private set; }

    /// <summary>
    /// One brain step's worth of learning, by weight perturbation, driven by
    /// <paramref name="satisfaction"/>.
    /// </summary>
    /// <remarks>
    /// Every weight gets a little noise, and is also nudged along the noise it got last step,
    /// scaled by satisfaction: satisfied keeps going the way it just went, dissatisfied goes back.
    /// At neutral it's just random drift.
    ///
    /// Satisfaction has diminishing returns: in the same direction as its running average, it's
    /// cut in proportion to that average, so a blissed-out brain barely learns from pleasure but
    /// still learns fully from pain.
    ///
    /// Past a connection's plasticity (see <see cref="ConnectionGene.Plasticity"/>), a change that
    /// would take its weight further from its birth value is damped exponentially in how far away it
    /// already is. That keeps learning from swamping the genetic differences between brains, which
    /// matters because compatibility compares the brains parents would pass on, learning included.
    /// A connection with no plasticity at all never changes.
    /// </remarks>
    /// <param name="effectiveness">
    /// How effective the nudge is, from 1 down towards 0 with age. The noise isn't affected.
    /// </param>
    /// <returns>How much the nudges changed the weights, added up, leaving out the noise.</returns>
    public float Learn(float satisfaction, float effectiveness)
    {
        var effective = effectiveness * (float.Sign(satisfaction) == float.Sign(SatisfactionAverage)
            ? satisfaction * (1 - float.Abs(SatisfactionAverage))
            : satisfaction);

        var blend = 1 / (this.world.FixedForNow.SatisfactionMemory * this.world.FixedForNow.BrainStepsPerSecond);
        SatisfactionAverage = float.Lerp(SatisfactionAverage, satisfaction, blend);

        var total = 0f;
        var connections = this.blueprint.Connections;
        for (var i = 0; i < this.weights.Length; i++)
        {
            var (_, _, birthWeight, plasticity) = connections[i];
            if (plasticity <= 0) continue;

            var noise = this.world.Randomness.NextGaussian() * this.world.FixedForNow.LearningNoiseSize;
            var nudge = effective * this.previousNoise[i];
            var change = noise + nudge;
            this.previousNoise[i] = noise;

            var drift = this.weights[i] - birthWeight;
            var excess = float.Abs(drift) - plasticity;
            if (excess > 0 && float.Sign(change) == float.Sign(drift))
            {
                var damping = float.Exp(-this.world.FixedForNow.DriftDampingSteepness * excess / plasticity);
                change *= damping;
                nudge *= damping;
            }

            this.weights[i] += change;
            this.learned[i] += nudge;
            total += float.Abs(nudge);
        }

        return total;
    }

    /// <summary>
    /// How far its weights have been moved since birth, on average, by learning and by the random changes it learns
    /// from. Between them they add up to where each weight is now, though they might be in opposite directions.
    /// </summary>
    public (float Learned, float Random) Drift
    {
        get
        {
            var connections = this.blueprint.Connections;
            var (byLearning, atRandom) = (0f, 0f);
            for (var i = 0; i < this.weights.Length; i++)
            {
                byLearning += float.Abs(this.learned[i]);
                atRandom += float.Abs(this.weights[i] - connections[i].Weight - this.learned[i]);
            }

            var count = int.Max(1, this.weights.Length);
            return (byLearning / count, atRandom / count);
        }
    }

    /// <summary>
    /// The blueprint this brain passes on to a child: its birth weights moved
    /// <see cref="FixedForNow.LearnedInheritance"/> of the way to what it has learned.
    /// </summary>
    /// <remarks>
    /// Only weights learn, so everything else is as it was born with.
    /// </remarks>
    public BrainBlueprint Seed()
        => new(
            this.blueprint.Hidden,
            [
                .. this.blueprint.Connections.Select((connection, i) => connection with
                {
                    Weight = float.Lerp(connection.Weight, this.weights[i], this.world.FixedForNow.LearnedInheritance),
                }),
            ],
            this.blueprint.Eyes);

    // Saving.

    /// <summary>
    /// What it has learned and what every neuron last output.
    /// </summary>
    internal BrainFile ToFile(float thinkingDue)
    {
        OrderedDictionary<string, NeuronStateFile> neurons = [];
        foreach (var (i, neuron) in this.blueprint.Neurons.Index())
        {
            neurons[neuron.Name] = new(this.activations[i], float.IsNaN(this.averages[i]) ? null : this.averages[i]);
        }

        OrderedDictionary<string, ConnectionStateFile> connections = [];
        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            connections[GenomeFiles.NameOf(connection)] = new(this.weights[i], this.previousNoise[i], this.learned[i]);
        }

        return new(thinkingDue, SatisfactionAverage, neurons, connections);
    }

    /// <summary>
    /// Puts back what <see cref="ToFile"/> saved, for a brain with the same blueprint. Anything there's
    /// nothing saved for, such as a connection added by hand, stays as it was born.
    /// </summary>
    internal void Restore(BrainFile file)
    {
        foreach (var neuron in this.blueprint.Neurons)
        {
            if (!file.Neurons.TryGetValue(neuron.Name, out var state)) continue;

            if (neuron != Inputs.Fix) this.activations[this.indices[neuron]] = state.Output;
            if (neuron.Operator is NeuronOperator.Change) this.averages[this.indices[neuron]] = state.Average ?? float.NaN;
        }

        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            if (!file.Connections.TryGetValue(GenomeFiles.NameOf(connection), out var state)) continue;

            (this.weights[i], this.previousNoise[i], this.learned[i]) = (state.Weight, state.LastNoise, state.Learned);
        }

        // As after a step, so that the next one can tell how much its inputs have changed.
        Array.Copy(this.activations, this.next, this.next.Length);

        SatisfactionAverage = file.SatisfactionAverage;
    }
}
