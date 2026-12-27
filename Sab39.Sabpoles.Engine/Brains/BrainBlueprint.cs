using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// One connection as inherited: the weight it is born with, and how far learning can easily take it
/// from that.
/// </summary>
/// <remarks>
/// A connection that's listed exists, whatever its weight, and one that isn't doesn't.
/// </remarks>
/// <param name="Plasticity">
/// How far the weight can drift from its birth value before drifting further starts being damped. At
/// zero it never changes at all. See <see cref="Brain.Learn"/>.
/// </param>
public sealed record ConnectionGene(NeuronId From, NeuronId To, float Weight, float Plasticity)
{
    /// <summary>
    /// A connection with the plasticity a newly formed one of that weight has.
    /// </summary>
    public static ConnectionGene Create(World world, NeuronId from, NeuronId to, float weight) => new(from, to, weight, StartingPlasticity(world, weight));

    public static float StartingPlasticity(World world, float weight) => (world.FixedForNow.DriftDampingFraction * float.Abs(weight)) + world.FixedForNow.DriftDampingFloor;
}

/// <summary>
/// The brain a sabpole is born with: the neurons between its inputs and outputs, how everything's
/// connected, the weights at birth, and the eyes that feed it.
/// </summary>
/// <remarks>
/// Part of the genome, so it never changes during a life. What learning changes is the running
/// <see cref="Brain"/> built from it.
///
/// The built-in inputs and outputs aren't listed, since every brain has them. A connection can come
/// from anything, outputs included, and go to anything but an input, itself included.
/// </remarks>
public sealed partial class BrainBlueprint
{
    public BrainBlueprint(ImmutableArray<NeuronId> hidden, ImmutableArray<ConnectionGene> connections, ImmutableArray<EyeGene> eyes)
        : this(hidden, connections, eyes, Outputs.All)
    {
    }

    private BrainBlueprint(ImmutableArray<NeuronId> hidden, ImmutableArray<ConnectionGene> connections, ImmutableArray<EyeGene> eyes, ImmutableArray<NeuronId> outputs)
    {
        Hidden = hidden;
        Connections = connections;
        Eyes = eyes;
        OutputNeurons = outputs;

        Sensors = [.. eyes.SelectMany(eye => eye.Sensors)];
        Neurons = [.. Inputs.BuiltIn, .. Sensors, .. hidden, .. outputs];
    }

    /// <summary>
    /// The neurons between the inputs and the outputs.
    /// </summary>
    public ImmutableArray<NeuronId> Hidden { get; }

    public ImmutableArray<ConnectionGene> Connections { get; }

    public ImmutableArray<EyeGene> Eyes { get; }

    /// <summary>
    /// Every output there is, or all but satisfaction for one that's <see cref="WithoutSatisfaction"/>.
    /// </summary>
    public ImmutableArray<NeuronId> OutputNeurons { get; }

    /// <summary>
    /// As much of it as there is in a world with these rules: all of it, or while
    /// <see cref="WorldRules.HardcodedSatisfaction"/> is on, only what's <see cref="WithoutSatisfaction"/>.
    /// </summary>
    /// <remarks>
    /// Everything but inheritance and saving goes by this, so that what's left out might as well not be there. A child still
    /// inherits that as it would anything else, so that it isn't all lost if satisfaction is only hardcoded for a while.
    /// </remarks>
    public BrainBlueprint Live(World world) => world.Rules.HardcodedSatisfaction ? WithoutSatisfaction : this;

    /// <summary>
    /// The same blueprint without satisfaction, anything connected to it, or any hidden neuron that did nothing except by way of it.
    /// </summary>
    internal BrainBlueprint WithoutSatisfaction
        => field ??= new BrainBlueprint(
            Hidden,
            [.. Connections.Where(connection => connection.From != Outputs.Satisfaction && connection.To != Outputs.Satisfaction)],
            Eyes,
            Outputs.All.Remove(Outputs.Satisfaction)).WithoutDisconnected();

    /// <summary>
    /// The inputs its eyes feed, eye by eye.
    /// </summary>
    public ImmutableArray<NeuronId> Sensors { get; }

    /// <summary>
    /// Every neuron it has: the inputs, then the hidden ones, then the outputs.
    /// </summary>
    public ImmutableArray<NeuronId> Neurons { get; }

    /// <summary>
    /// How many of <see cref="Neurons"/>, from the first, are inputs.
    /// </summary>
    public int InputCount => Inputs.BuiltIn.Length + Sensors.Length;
}
