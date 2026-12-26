using System.Numerics;

using Sab39.Sabpoles.Engine;
using Sab39.Sabric.UI;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// How the arena is looked at: how much of it fits on screen, how far in and out the camera can
/// zoom, and how much detail a sabpole is drawn with at a given size on screen.
/// </summary>
public static class ArenaLayout
{
    /// <summary>
    /// How much of the world fits on screen at zoom 1, in world units: a screenful that sabpoles
    /// are comfortably big in.
    /// </summary>
    public static Vector2 Extent => new(300, 200);

    /// <summary>
    /// Zoomed out far enough to see the whole world at once.
    /// </summary>
    public static float MinZoom => float.Min(Extent.X / SabpolesSpace.WorldSize.X, Extent.Y / SabpolesSpace.WorldSize.Y);

    public const float MaxZoom = 6;

    // How big a sabpole has to look, as radius times zoom in screen-view units, to be drawn with
    // each level of detail. At zoom 1 a sabpole of radius 4 is 4.

    /// <summary>
    /// Brain, fertility symbol, mating signs, and the irises and pupils in the eyes.
    /// </summary>
    public const float FineDetailSize = 3;

    /// <summary>
    /// Eyeballs, fins and pregnancy. Below this, just the body and tail.
    /// </summary>
    public const float CoarseDetailSize = 1.2f;

    /// <summary>
    /// The squares the camera can see, plus <paramref name="margin"/> more all round, as columns and
    /// rows counted on past the world's edges rather than wrapped: column -1 is the last column of
    /// the world, drawn to the left of the first.
    /// </summary>
    /// <param name="visibleExtent">
    /// How much is actually on screen at zoom 1, which is more than the camera's extent one way
    /// when the view's element isn't the same shape.
    /// </param>
    /// <remarks>
    /// The camera never rotates, so the view is just that extent over its zoom, centred on it.
    /// </remarks>
    public static (int FirstColumn, int LastColumn, int FirstRow, int LastRow) VisibleSquares(WorldGrid grid, Camera camera, Vector2 visibleExtent, int margin)
    {
        var half = visibleExtent / (2 * camera.Zoom);
        var size = grid.SquareSize;

        return (
            (int)float.Floor((camera.Position.X - half.X) / size) - margin,
            (int)float.Floor((camera.Position.X + half.X) / size) + margin,
            (int)float.Floor((camera.Position.Y - half.Y) / size) - margin,
            (int)float.Floor((camera.Position.Y + half.Y) / size) + margin);
    }

    /// <summary>
    /// Where the copy of the world that an unwrapped column and row fall in sits, relative to the
    /// world itself.
    /// </summary>
    public static Vector2 CopyOffset(WorldGrid grid, int column, int row)
        => new(
            (float)Math.Floor(column / (double)grid.Columns) * SabpolesSpace.WorldSize.X,
            (float)Math.Floor(row / (double)grid.Rows) * SabpolesSpace.WorldSize.Y);
}
