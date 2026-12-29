using System.Globalization;

using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// The colour a sabpole is drawn in, for everything that shows one: its own hue, fading towards
/// grey as it runs out of energy. Rounded to whole degrees and percentages, so that it only changes
/// when it would look different.
/// </summary>
public static class SabpoleColours
{
    public const float FullSaturation = 65;

    // Invariant, because a culture that writes a decimal comma would break it.
    public static string Fill(Sabpole sabpole)
        => string.Create(CultureInfo.InvariantCulture, $"hsl({sabpole.Anatomy.Hue:F0} {FullSaturation * sabpole.EnergyFraction:F0}% 55%)");

    public static string FillStyle(Sabpole sabpole) => $"fill: {Fill(sabpole)}";
}
