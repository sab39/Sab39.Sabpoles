using System.Globalization;

using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// The colour meat is drawn in, whether it's a corpse or in a stomach.
/// </summary>
public static class MeatColours
{
    /// <summary>
    /// From a pale grey for meat that's worth nothing towards a deep red the richer it is. Lighter as well as greyer, since small dark ones look much the same otherwise.
    /// </summary>
    public static string Fill(Corpse corpse) => Fill(corpse.Hue, corpse.Saturation);

    /// <inheritdoc cref="Fill(Corpse)"/>
    public static string Fill(World world, float richness) => Fill(world.Rules.CorpseHue, Corpse.GetSaturation(world, richness));

    private static string Fill(float hue, float saturation)
        => string.Create(CultureInfo.InvariantCulture, $"hsl({hue:F0} {saturation * 100:F0}% {float.Lerp(65, 25, saturation):F0}%)");
}
