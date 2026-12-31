using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// What senses of smell cost, and what sabpoles smell of.
/// </summary>
[Settings]
public sealed class ScentSettings
{
    /// <summary>
    /// How much having each sense of smell adds to the cost of staying alive, as a fraction of what only being alive costs.
    /// </summary>
    [Rule("Energy and aging")]
    public float ScentUpkeep { get; set; } = 0.05f;

    /// <summary>
    /// How far away the strongest smell there can be of a sabpole that's willing to mate reaches, in world units. A weaker one reaches less far, in proportion.
    /// </summary>
    [Rule("Mating", Min = 1)]
    public float PheromoneReach { get; set; } = 25;

    /// <summary>
    /// How strongly a sabpole that isn't willing to mate at all smells, as a fraction of how strongly one that couldn't be more willing does.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float LeastPheromone { get; set; } = 0.2f;
}
