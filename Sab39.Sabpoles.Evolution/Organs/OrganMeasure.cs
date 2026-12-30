using System.Collections.Immutable;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Something about organs that's worth watching over a whole population, such as how big they are.
/// </summary>
/// <param name="Name">What it's called in a saved world.</param>
/// <param name="Title">What it's called on screen, for more than one sabpole.</param>
/// <param name="GetValue">How much of it a body has, or null for one that doesn't count.</param>
public sealed record OrganMeasure(string Name, string Title, Func<SabpoleBody, float?> GetValue)
{
    /// <summary>
    /// Whether it's always a whole number. If not, it's counted in tenths.
    /// </summary>
    public bool IsWhole { get; init; }

    /// <summary>
    /// Anything more there is to say about it.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// Every one that any type of organ has.
    /// </summary>
    public static ImmutableArray<OrganMeasure> All => OrganMeasures.All;

    // Apart, so that a type of organ can make some without every other type being needed first.
    private static class OrganMeasures
    {
        public static ImmutableArray<OrganMeasure> All { get; } = [.. OrganTypes.All.SelectMany(type => type.Measures).DistinctBy(measure => measure.Name)];
    }
}
