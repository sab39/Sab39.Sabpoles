using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// What being able to eat costs, and what it leaves in the ground.
/// </summary>
[Settings]
public sealed class EatingSettings
{
    /// <summary>
    /// How much being able to eat adds to the cost of staying alive, for one that's as willing to eat as can be, as a fraction of what
    /// only being alive costs, per unit of <see cref="Organs.SabpoleBody.PlantEatingEfficiency"/>, or of <see cref="StomachOrgan.MeatEatingEfficiency"/>. The same whether or not there's anything to eat.
    /// </summary>
    /// <remarks>
    /// Marginal: a founder pays an extra fiftieth of what resting costs for it.
    /// </remarks>
    [Rule("Energy and aging")]
    public float EatingUpkeep { get; set; } = 0.01f;

    /// <summary>
    /// How much of <see cref="EatingUpkeep"/> one that isn't willing to eat at all still pays, as a fraction.
    /// </summary>
    [Rule("Energy and aging", Max = 1)]
    public float LeastEatingUpkeep { get; set; } = 0.25f;

    /// <summary>
    /// About how efficient eating has to be for it to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepEating { get; set; } = 20;

    /// <summary>
    /// What being this good at eating one kind of food adds to the cost of staying alive, as a fraction of what only being alive costs.
    /// </summary>
    internal float GetUpkeep(float efficiency, float willingness) => EatingUpkeep * SuperLinear.Of(efficiency, SteepEating) * float.Lerp(LeastEatingUpkeep, 1, willingness);

    /// <summary>
    /// How much nourishment a sabpole leaves in the ground under it by eating, per unit of plant area
    /// it eats.
    /// </summary>
    /// <remarks>
    /// Much less than a small plant uses up in growing that much (see
    /// <see cref="GrowthNourishmentPerArea"/>), so that a crowd eating everything that sprouts doesn't
    /// keep the ground under it nourished by that alone.
    /// </remarks>
    [Rule("Nourishment")]
    public float EatenNourishmentPerArea { get; set; } = 0.05f;
}
