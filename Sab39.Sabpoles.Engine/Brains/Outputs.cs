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
    /// How hard it swims forward. Only the positive half does anything: a sabpole can't swim
    /// backwards.
    /// </summary>
    public static NeuronId Thrust { get; } = new("mov");

    /// <summary>
    /// Which way, and how hard, it turns: positive is clockwise on screen.
    /// </summary>
    public static NeuronId Turn { get; } = new("trn");

    public static NeuronId WillingnessToFather { get; } = new("dad");
    public static NeuronId WillingnessToMother { get; } = new("mom");
    public static NeuronId WillingnessToGiveBirth { get; } = new("bab");
    public static NeuronId WillingnessToEat { get; } = new("eat");

    /// <summary>
    /// How satisfied it is with how things are going, from -1 to 1: what drives lifetime learning.
    /// See <see cref="Brain.Learn"/>.
    /// </summary>
    public static NeuronId Satisfaction { get; } = new("sat");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NeuronId> All { get; }
        = [Thrust, Turn, WillingnessToFather, WillingnessToMother, WillingnessToGiveBirth, WillingnessToEat, Satisfaction];
}
