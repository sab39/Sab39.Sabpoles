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
    private readonly BrainBlueprint blueprint;

    private readonly FrozenDictionary<NeuronId, int> indices;

    // One entry per connection in each.
    private readonly int[] sources;
    private readonly int[] targets;
    private readonly float[] weights;
    private readonly float[] previousNoise;

    // One entry per neuron in each, in the order the blueprint has them, so the inputs are first.
    private float[] activations;
    private float[] next;

    public Brain(BrainBlueprint blueprint)
    {
        this.blueprint = blueprint;

        this.indices = blueprint.Neurons.Index().ToFrozenDictionary(pair => pair.Item, pair => pair.Index);

        this.sources = [.. blueprint.Connections.Select(connection => this.indices[connection.From])];
        this.targets = [.. blueprint.Connections.Select(connection => this.indices[connection.To])];
        this.weights = [.. blueprint.Connections.Select(connection => connection.Weight)];
        this.previousNoise = new float[this.weights.Length];

        this.activations = new float[blueprint.Neurons.Length];
        this.next = new float[blueprint.Neurons.Length];

        SetInput(Inputs.Fix, 1);

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, because in the starting brain everything reaches an
        // output through one hidden neuron.
        Step();
        Step();
    }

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

    public void Step()
    {
        Array.Clear(this.next);
        for (var i = 0; i < this.weights.Length; i++) this.next[this.targets[i]] += this.weights[i] * this.activations[this.sources[i]];

        // An input holds whatever it was last set to; everything else is squashed.
        var inputCount = this.blueprint.InputCount;
        Array.Copy(this.activations, this.next, inputCount);
        for (var i = inputCount; i < this.next.Length; i++) this.next[i] = float.Tanh(this.next[i]);

        (this.activations, this.next) = (this.next, this.activations);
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
    public void Learn(float satisfaction, float effectiveness)
    {
        var effective = effectiveness * (float.Sign(satisfaction) == float.Sign(SatisfactionAverage)
            ? satisfaction * (1 - float.Abs(SatisfactionAverage))
            : satisfaction);

        var blend = 1 / (FixedForNow.SatisfactionMemory * FixedForNow.BrainStepsPerSecond);
        SatisfactionAverage = float.Lerp(SatisfactionAverage, satisfaction, blend);

        var connections = this.blueprint.Connections;
        for (var i = 0; i < this.weights.Length; i++)
        {
            var (_, _, birthWeight, plasticity) = connections[i];
            if (plasticity <= 0) continue;

            var noise = Randomness.NextGaussian() * FixedForNow.LearningNoiseSize;
            var change = noise + (effective * this.previousNoise[i]);
            this.previousNoise[i] = noise;

            var drift = this.weights[i] - birthWeight;
            var excess = float.Abs(drift) - plasticity;
            if (excess > 0 && float.Sign(change) == float.Sign(drift))
            {
                change *= float.Exp(-FixedForNow.DriftDampingSteepness * excess / plasticity);
            }

            this.weights[i] += change;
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
                    Weight = float.Lerp(connection.Weight, this.weights[i], FixedForNow.LearnedInheritance),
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
        foreach (var neuron in this.blueprint.Neurons) neurons[neuron.Name] = new(this[neuron]);

        OrderedDictionary<string, ConnectionStateFile> connections = [];
        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            connections[GenomeFiles.NameOf(connection)] = new(this.weights[i], this.previousNoise[i]);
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
            if (neuron != Inputs.Fix && file.Neurons.TryGetValue(neuron.Name, out var state)) this.activations[this.indices[neuron]] = state.Output;
        }

        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            if (!file.Connections.TryGetValue(GenomeFiles.NameOf(connection), out var state)) continue;

            (this.weights[i], this.previousNoise[i]) = (state.Weight, state.LastNoise);
        }

        SatisfactionAverage = file.SatisfactionAverage;
    }
}
