using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// The outputs every brain has, and what each one drives.
/// </summary>
/// <remarks>
/// An output with nothing connected to it sits at zero, which every willingness reads
/// as an average 0.5.
///
/// An output can feed other neurons too, as any neuron can.
/// </remarks>
public static class Outputs
{
    /// <summary>
    /// How hard it swims forward, or if it's negative, how hard it holds still over the ground. A
    /// sabpole can't swim backwards.
    /// </summary>
    public static NeuronId Thrust { get; } = new("mov");

    /// <summary>
    /// Which way, and how hard, it turns: positive is clockwise on screen.
    /// </summary>
    public static NeuronId Turn { get; } = new("trn");

    public static NeuronId WillingnessToFather { get; } = new("dad");
    public static NeuronId WillingnessToMother { get; } = new("mom");
    public static NeuronId WillingnessToEat { get; } = new("eat");

    /// <summary>
    /// How satisfied it is with how things are going, from -1 to 1: what drives lifetime learning.
    /// See <see cref="Brain.Learn"/>. While
    /// <see cref="WorldRules.HardcodedSatisfaction"/> is on, it might as well not be there: see <see cref="BrainBlueprint.Live"/>.
    /// </summary>
    public static NeuronId Satisfaction { get; } = new("sat");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NeuronId> All { get; }
        = [Thrust, Turn, WillingnessToFather, WillingnessToMother, WillingnessToEat, Satisfaction];
}
