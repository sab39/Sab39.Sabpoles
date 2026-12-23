using System.Collections.Frozen;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every node last output.
/// </summary>
/// <remarks>
/// Built from a <see cref="BrainBlueprint"/>, and the copy that lifetime learning changes.
///
/// Every node reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each node a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly BrainBlueprint blueprint;

    private readonly FrozenDictionary<NodeId, int> indices;
    private readonly NodeId[] ids;
    private readonly NodeKind[] kinds;
    private readonly float[] biases;

    // One entry per connection in each.
    private readonly int[] sources;
    private readonly int[] targets;
    private readonly float[] birthWeights;
    private readonly float[] weights;
    private readonly float[] previousNoise;

    private float[] activations;
    private float[] next;

    public Brain(BrainBlueprint blueprint)
    {
        this.blueprint = blueprint;

        this.indices = blueprint.Nodes.Select((node, index) => (node.Id, index)).ToFrozenDictionary(pair => pair.Id, pair => pair.index);
        this.ids = [.. blueprint.Nodes.Select(node => node.Id)];
        this.kinds = [.. blueprint.Nodes.Select(node => node.Kind)];
        this.biases = [.. blueprint.Nodes.Select(node => node.Bias)];

        this.sources = [.. blueprint.Connections.Select(connection => this.indices[connection.From])];
        this.targets = [.. blueprint.Connections.Select(connection => this.indices[connection.To])];
        this.birthWeights = [.. blueprint.Connections.Select(connection => connection.Weight)];
        this.weights = [.. this.birthWeights];
        this.previousNoise = new float[this.weights.Length];

        this.activations = new float[this.biases.Length];
        this.next = new float[this.biases.Length];

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, because in the starting brain everything reaches an
        // output through one hidden node.
        Step();
        Step();
    }

    /// <summary>
    /// What a node last output, from -1 to 1.
    /// </summary>
    public float this[NodeId id] => this.activations[this.indices[id]];

    /// <summary>
    /// Sets what an input node reads, for the next step to see.
    /// </summary>
    public void SetInput(NodeId id, float value) => this.activations[this.indices[id]] = value;

    /// <summary>
    /// Every connection, with the weight it has now.
    /// </summary>
    public IEnumerable<(NodeId From, NodeId To, float Weight)> Connections
        => this.weights.Select((weight, i) => (this.ids[this.sources[i]], this.ids[this.targets[i]], weight));

    public void Step()
    {
        for (var i = 0; i < this.next.Length; i++) this.next[i] = this.biases[i];

        for (var i = 0; i < this.weights.Length; i++) this.next[this.targets[i]] += this.weights[i] * this.activations[this.sources[i]];

        for (var i = 0; i < this.next.Length; i++)
        {
            // An input holds whatever it was last set to; everything else is squashed.
            this.next[i] = this.kinds[i] is NodeKind.Input ? this.activations[i] : float.Tanh(this.next[i]);
        }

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
    /// Past a distance from its birth value that grows with the birth value's size (see
    /// <see cref="FixedForNow.DriftDampingFraction"/>), a change that would take a weight further
    /// away is damped exponentially in how far away it already is. That keeps
    /// learning from swamping the genetic differences between brains, which matters because
    /// compatibility compares the brains parents would pass on, learning included.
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

        for (var i = 0; i < this.weights.Length; i++)
        {
            var noise = Randomness.NextGaussian() * FixedForNow.LearningNoiseSize;
            var change = noise + (effective * this.previousNoise[i]);
            this.previousNoise[i] = noise;

            var drift = this.weights[i] - this.birthWeights[i];
            var start = (FixedForNow.DriftDampingFraction * float.Abs(this.birthWeights[i])) + FixedForNow.DriftDampingFloor;
            var excess = float.Abs(drift) - start;
            if (excess > 0 && float.Sign(change) == float.Sign(drift))
            {
                change *= float.Exp(-FixedForNow.DriftDampingSteepness * excess / start);
            }

            this.weights[i] += change;
        }
    }

    /// <summary>
    /// The blueprint this brain passes on to a child: its birth weights moved
    /// <see cref="FixedForNow.LearnedInheritance"/> of the way to what it has learned.
    /// </summary>
    /// <remarks>
    /// Only weights learn, so the nodes and their biases, and the eyes, are as it was born with.
    /// </remarks>
    public BrainBlueprint Seed()
        => new(
            this.blueprint.Nodes,
            [
                .. this.blueprint.Connections.Select((connection, i) => connection with
                {
                    Weight = float.Lerp(this.birthWeights[i], this.weights[i], FixedForNow.LearnedInheritance),
                }),
            ],
            this.blueprint.Eyes);

    // Saving.

    /// <summary>
    /// What it has learned and what it last output, by the names in <see cref="PlannedNames"/>.
    /// </summary>
    /// <remarks>
    /// Biases don't learn, so as connections they have the weight they were born with.
    /// </remarks>
    internal BrainFile ToFile(float thinkingDue)
    {
        PlannedNames names = new(this.blueprint);

        OrderedDictionary<string, NeuronStateFile> neurons = [];
        for (var i = 0; i < this.ids.Length; i++) neurons[names[this.ids[i]]] = new(this.activations[i]);

        OrderedDictionary<string, ConnectionStateFile> connections = [];
        for (var i = 0; i < this.ids.Length; i++) connections[names.BiasOf(this.ids[i])] = new(this.biases[i], 0);

        for (var i = 0; i < this.weights.Length; i++)
        {
            foreach (var name in names.ConnectionsOf(this.blueprint.Connections[i])) connections[name] = new(this.weights[i], this.previousNoise[i]);
        }

        return new(thinkingDue, SatisfactionAverage, neurons, connections);
    }

    /// <summary>
    /// Puts back what <see cref="ToFile"/> saved, for a brain with the same blueprint.
    /// </summary>
    internal void Restore(BrainFile file)
    {
        PlannedNames names = new(this.blueprint);

        for (var i = 0; i < this.ids.Length; i++) this.activations[i] = Find(file.Neurons, names[this.ids[i]]).Output;

        for (var i = 0; i < this.weights.Length; i++)
        {
            var connection = Find(file.Connections, names.ConnectionsOf(this.blueprint.Connections[i]).First());
            (this.weights[i], this.previousNoise[i]) = (connection.Weight, connection.LastNoise);
        }

        SatisfactionAverage = file.SatisfactionAverage;
    }

    private static T Find<T>(OrderedDictionary<string, T> values, string name)
        => values.TryGetValue(name, out var value) ? value : throw new InvalidDataException($"The brain's state has nothing for {name}.");
}
