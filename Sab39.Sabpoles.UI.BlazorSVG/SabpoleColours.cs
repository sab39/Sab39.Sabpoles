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

    /// <summary>
    /// What one that's full of energy and isn't hurt is drawn in, or darker.
    /// </summary>
    /// <param name="hue">Its hue.</param>
    /// <param name="brightness">How near it is to that, from 0 for black to 1.</param>
    public static (byte Red, byte Green, byte Blue) Darkened(float hue, float brightness)
    {
        const float lightness = FullLightness / 100;
        var reach = FullSaturation / 100 * float.Min(lightness, 1 - lightness);

        // How CSS says to work out what an hsl colour is.
        byte part(float offset)
        {
            var place = (offset + (hue / 30)) % 12;
            return (byte)float.Round(255 * brightness * (lightness - (reach * float.Clamp(float.Min(place - 3, 9 - place), -1, 1))));
        }

        return (part(0), part(8), part(4));
    }

    public static string FillStyle(Sabpole sabpole) => $"fill: {Fill(sabpole)}";
}
