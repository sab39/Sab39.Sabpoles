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
    public float PheromoneReach { get; set; } = 40;

    /// <summary>
    /// How far away the strongest smell of meat there can be reaches, in world units. A weaker one reaches less far, in proportion.
    /// </summary>
    [Rule("Corpses and meat", Min = 1)]
    public float MeatScentReach { get; set; } = 40;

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

    /// <summary>
    /// How good smelling something as strongly as can be feels, for each sense of smell, if it's any use to the sabpole: see <see cref="ScentOrganBase.GetAppeal"/>. A weaker smell feels proportionally less good.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float ScentSatisfaction { get; set; } = 0.05f;

    /// <summary>
    /// How good it feels for a smell to be getting stronger by <see cref="FastScentRise"/> or faster, on top of that. Getting stronger more slowly feels proportionally less good. Getting weaker doesn't feel bad.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float RisingScentSatisfaction { get; set; } = 0.15f;

    /// <summary>
    /// How much stronger a smell has to get in a second to feel as good as that can, where 1 is as strong as a smell can be.
    /// </summary>
    [Rule("Satisfaction", Min = 0.001f)]
    public float FastScentRise { get; set; } = 0.1f;

    /// <summary>
    /// About how long ago a smell is compared with, for whether it's getting stronger, in seconds.
    /// </summary>
    [Rule("Satisfaction", Min = 0.01f)]
    public float ScentMemory { get; set; } = 2;
}
