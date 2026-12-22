using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// The input nodes the founders' brains have, and what each one senses.
/// </summary>
/// <remarks>
/// In the order they're drawn going clockwise round the front of the brain, so the eyes are on
/// their own sides, the forward eye is in the middle, and the rest are between them. The eyes can split, so a descendant may have
/// others in their place: see <see cref="NodeId"/>.
/// </remarks>
public static class Inputs
{
    /// <summary>
    /// How much the founders' left eye can see: see <see cref="Vision"/>.
    /// </summary>
    public static NodeId LeftEye { get; } = new("eye1");

    /// <summary>
    /// How full of energy it is: -1 empty, 0 half full, 1 full.
    /// </summary>
    public static NodeId Energy { get; } = new("energy");

    /// <summary>
    /// How much the founders' forward eye can see: the one tuned to their own violet, so it sees
    /// other sabpoles and not plants. See <see cref="Vision"/>.
    /// </summary>
    public static NodeId ForwardEye { get; } = new("eye3");

    /// <summary>
    /// How much plant it is overlapping, as a fraction of its own area, up to 1.
    /// </summary>
    public static NodeId Food { get; } = new("food");

    /// <summary>
    /// How much the founders' right eye can see: see <see cref="Vision"/>.
    /// </summary>
    public static NodeId RightEye { get; } = new("eye2");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NodeId> All { get; } = [LeftEye, Energy, ForwardEye, Food, RightEye];
}
