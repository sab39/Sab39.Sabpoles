using System.Numerics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a sabpole's two eyes see: one number each, for how much there is in view.
/// </summary>
/// <remarks>
/// Each eye's field of view is <see cref="FixedForNow.EyeFieldOfView"/> wide, turned
/// <see cref="FixedForNow.EyeAngle"/> off straight ahead to its own side. Everything in view adds
/// its proximity times its centrality: proximity falling from 1 at the viewer's centre to 0 at
/// <see cref="FixedForNow.SightRange"/>, and centrality from 1 in the middle of that eye's field to
/// 0 at its edge. So something close and dead ahead counts for a lot, and the far edge of the field
/// counts for nothing.
///
/// Plants and sabpoles look the same, and size doesn't count. Distances are the short way round
/// the wrapping world.
/// </remarks>
public static class Vision
{
    public static (float Left, float Right) See(Sabpole viewer, float rotation, IEnumerable<SabpolesObjectBase> surroundings)
    {
        var left = 0f;
        var right = 0f;

        foreach (var other in surroundings)
        {
            if (other == viewer) continue;

            var offset = WrappedOffset(other.Position - viewer.Position);
            var distance = offset.Length();
            if (distance >= FixedForNow.SightRange) continue;

            var proximity = 1 - (distance / FixedForNow.SightRange);
            var angle = Normalized(float.Atan2(offset.Y, offset.X) - rotation);

            // Negative angles are to the left, since positive is clockwise on screen.
            left += proximity * Centrality(angle + FixedForNow.EyeAngle);
            right += proximity * Centrality(angle - FixedForNow.EyeAngle);
        }

        return (left, right);
    }

    /// <summary>
    /// How near the middle of an eye's field something is, from 1 in the middle to 0 at the edge
    /// and beyond, given how far off the middle it is.
    /// </summary>
    private static float Centrality(float offMiddle)
        => float.Max(0, 1 - (float.Abs(offMiddle) / (FixedForNow.EyeFieldOfView / 2)));

    /// <summary>
    /// An angle brought into -π to π.
    /// </summary>
    private static float Normalized(float angle) => float.Ieee754Remainder(angle, float.Tau);

    /// <summary>
    /// An offset shortened to the way round the wrapping world that is shortest on each axis.
    /// </summary>
    private static Vector2 WrappedOffset(Vector2 offset)
        => new(
            float.Ieee754Remainder(offset.X, SabpolesSpace.WorldSize.X),
            float.Ieee754Remainder(offset.Y, SabpolesSpace.WorldSize.Y));
}
