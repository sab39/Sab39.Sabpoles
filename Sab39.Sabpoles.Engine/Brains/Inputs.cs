using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// The input nodes every brain has, and what each one senses.
/// </summary>
/// <remarks>
/// Left before right, which is the order they're drawn in going clockwise round the front of the
/// brain.
/// </remarks>
public static class Inputs
{
    /// <summary>
    /// How much the left eye can see: see <see cref="Vision"/>.
    /// </summary>
    public static NodeId LeftEye { get; } = new("leftEye");

    /// <summary>
    /// How much the right eye can see: see <see cref="Vision"/>.
    /// </summary>
    public static NodeId RightEye { get; } = new("rightEye");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NodeId> All { get; } = [LeftEye, RightEye];
}
