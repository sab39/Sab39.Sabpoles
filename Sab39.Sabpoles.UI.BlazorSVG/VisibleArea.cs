using System.Numerics;

using Sab39.Sabric.UI;
using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// How much of the view is really on screen, for anything deciding whether it can be seen.
/// </summary>
/// <remarks>
/// One shared object, passed down as a fixed cascading value and updated in place when the view's
/// element changes size, so a resize doesn't re-render anything by itself: whatever reads it picks
/// the new size up the next time it looks.
/// </remarks>
public sealed class VisibleArea
{
    /// <summary>
    /// How much of the view is on screen at zoom 1, in view units: at least the nominal extent, and
    /// more one way when the view's element isn't the same shape.
    /// </summary>
    public Vector2 Extent { get; set; } = ArenaLayout.Extent;

    /// <summary>
    /// Whether anything within <paramref name="margin"/> of <paramref name="position"/> could be on
    /// screen through <paramref name="camera"/>, counting the copies drawn past the world's edges.
    /// </summary>
    /// <remarks>
    /// The short way round the wrapping world, which is what makes the copies count: whichever copy
    /// is nearest the middle of the view is the one that would show.
    /// </remarks>
    public bool Shows(Camera camera, Vector2 position, float margin)
    {
        var reach = (Extent / (2 * camera.Zoom)) + new Vector2(margin);
        var offset = Torus.Offset(camera.Position, position);

        return float.Abs(offset.X) <= reach.X && float.Abs(offset.Y) <= reach.Y;
    }
}
