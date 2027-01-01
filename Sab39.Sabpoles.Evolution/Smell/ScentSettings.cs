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
    public float PheromoneReach { get; set; } = 15;

    /// <summary>
    /// How far away the strongest smell of meat there can be reaches, in world units. A weaker one reaches less far, in proportion.
    /// </summary>
    [Rule("Corpses and meat", Min = 1)]
    public float MeatScentReach { get; set; } = 20;

    /// <summary>
    /// How much meat there has to be in a corpse, by its area times how rich it is, for it to smell half as strong as anything can. Twice as much smells three quarters as strong.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float HalfScentMeat { get; set; } = 0.55f;

    /// <summary>
    /// How strongly a sabpole that isn't willing to mate at all smells, as a fraction of how strongly one that couldn't be more willing does.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float LeastPheromone { get; set; } = 0.2f;
}
