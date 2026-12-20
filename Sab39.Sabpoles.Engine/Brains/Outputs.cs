using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// The output nodes every brain has, and what each one drives.
/// </summary>
/// <remarks>
/// An output with nothing connected to it and no bias sits at zero, which every willingness reads
/// as an average 0.5.
/// </remarks>
public static class Outputs
{
    /// <summary>
    /// How hard it swims forward. Only the positive half does anything: a sabpole can't swim
    /// backwards.
    /// </summary>
    public static NodeId Thrust { get; } = new("thrust");

    /// <summary>
    /// Which way, and how hard, it turns: positive is clockwise on screen.
    /// </summary>
    public static NodeId Turn { get; } = new("turn");

    public static NodeId WillingnessToFather { get; } = new("father");
    public static NodeId WillingnessToMother { get; } = new("mother");
    public static NodeId WillingnessToGiveBirth { get; } = new("birth");
    public static NodeId WillingnessToEat { get; } = new("eat");

    /// <summary>
    /// How satisfied it is with how things are going, from -1 to 1: what drives lifetime learning.
    /// See <see cref="Brain.Learn"/>.
    /// </summary>
    public static NodeId Satisfaction { get; } = new("satisfaction");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NodeId> All { get; }
        = [Thrust, Turn, WillingnessToFather, WillingnessToMother, WillingnessToGiveBirth, WillingnessToEat, Satisfaction];
}
