using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every scalar gene there is.
/// </summary>
public static class Genes
{
    /// <summary>
    /// Body colour, in degrees round the colour wheel.
    /// </summary>
    public static GeneDescriptor Hue { get; } = new(nameof(Hue), 0, 360, 4, isCircular: true);

    /// <summary>
    /// The size growth heads towards, in world units of radius.
    /// </summary>
    public static GeneDescriptor AdultRadius { get; } = new(nameof(AdultRadius), 1.5f, 8, 0.1f);

    /// <summary>
    /// How fast it grows, as the fraction of the remaining way to adult size covered per second.
    /// </summary>
    /// <remarks>
    /// So growth is fast while small and slows as it nears adult size. It runs in the womb too,
    /// which is what makes a newborn's size depend on both this and how long the pregnancy lasted.
    /// </remarks>
    public static GeneDescriptor GrowthRate { get; } = new(nameof(GrowthRate), 0.01f, 1, 0.01f);

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<GeneDescriptor> All { get; } = [Hue, AdultRadius, GrowthRate];
}
