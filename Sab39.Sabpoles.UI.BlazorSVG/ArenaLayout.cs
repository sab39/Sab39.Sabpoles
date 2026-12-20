using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// Where things go in the SVG: the arena, and the column beside it where every living sabpole has
/// a marker showing its generation, its age and its energy.
/// </summary>
/// <remarks>
/// In one place because the page draws the column's background and each sabpole's view draws its
/// own marker in it.
/// </remarks>
public static class ArenaLayout
{
    public static float ColumnWidth => 24;

    public static float ViewWidth => SabpolesSpace.WorldSize.X + ColumnWidth;
    public static float ViewHeight => SabpolesSpace.WorldSize.Y;

    public static float ColumnLeft => SabpolesSpace.WorldSize.X;
    public static float ColumnCentre => ColumnLeft + (ColumnWidth / 2);

    /// <summary>
    /// The id of the clip path that keeps things drawn in the arena out of the column.
    /// </summary>
    public const string ArenaClipId = "sabpoles-arena";

    /// <summary>
    /// The age a marker reaches the top of the column at, in seconds. Older sabpoles stay there.
    /// </summary>
    public const float ColumnAgeSpan = 400;

    public const float MarkerRadius = 3.5f;

    /// <summary>
    /// How far either side of the column's middle a marker moves, from empty to full.
    /// </summary>
    public const float MarkerEnergySpread = 7;

    /// <summary>
    /// Where a sabpole's marker goes: higher the older it is, and further right the more energy it
    /// has, so markers spread out rather than all piling up together.
    /// </summary>
    public static (float X, float Y) MarkerPosition(Sabpole sabpole)
    {
        var bottom = ViewHeight - MarkerRadius;
        var top = MarkerRadius;
        var age = float.Clamp(sabpole.Age / ColumnAgeSpan, 0, 1);

        return (ColumnCentre + (MarkerEnergySpread * ((2 * sabpole.EnergyFraction) - 1)), float.Lerp(bottom, top, age));
    }
}
