using System.Globalization;

using Sab39.Sabpoles.Evolution;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// The colour a sabpole is drawn in, for everything that shows one: its own hue, fading towards
/// grey as it runs out of energy, and towards black the worse it's hurt. Rounded to whole degrees and percentages, so that it only changes
/// when it would look different.
/// </summary>
public static class SabpoleColours
{
    public const float FullSaturation = 65;

    private const float FullLightness = 55;
    private const float DyingLightness = 5;

    // Invariant, because a culture that writes a decimal comma would break it.
    public static string Fill(Sabpole sabpole)
        => string.Create(CultureInfo.InvariantCulture, $"hsl({sabpole.Hue:F0} {FullSaturation * sabpole.EnergyFraction:F0}% {float.Lerp(FullLightness, DyingLightness, sabpole.Injury):F0}%)");

    public static string FillStyle(Sabpole sabpole) => $"fill: {Fill(sabpole)}";
}
