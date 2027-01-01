using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// What corpses are worth, and what it takes to live on them.
/// </summary>
[Settings]
public sealed class MeatSettings
{
    /// <summary>
    /// How rich the corpse is of a sabpole that died with no energy left, if it could hold the usual amount for its size. One that could hold less, as those with stomachs can, leaves a proportionally poorer one.
    /// </summary>
    [Rule("Corpses and meat")]
    public float CorpseRichness { get; set; } = 1;

    /// <summary>
    /// How much richer it is for as much energy as the usual amount it could hold for its size. Less energy makes it proportionally less richer.
    /// </summary>
    [Rule("Corpses and meat")]
    public float CorpseEnergyRichness { get; set; } = 1;

    /// <summary>
    /// How much each unit of area eaten of a corpse with a <see cref="Corpse.Richness"/> of 1 puts in a stomach, before how plentiful energy is: see <see cref="World.EnergyMultiplier"/>. 1 is what fills one of size 1 for
    /// each unit of its sabpole's own area.
    /// </summary>
    [Rule("Corpses and meat")]
    public float MeatFilling { get; set; } = 9;

    /// <summary>
    /// How much energy there is in what it takes to fill a stomach of size 1, for each unit of its sabpole's area, if it's digested perfectly.
    /// </summary>
    /// <remarks>
    /// Apart from how filling meat is, since this is about what a sabpole can make of it rather than about the meat.
    /// </remarks>
    [Rule("Corpses and meat")]
    public float StomachEnergy { get; set; } = 2;

    /// <summary>
    /// How much of the nourishment a corpse would have left by decaying it leaves by being eaten, as a fraction.
    /// </summary>
    [Rule("Corpses and meat", Max = 1)]
    public float EatenMeatNourishment { get; set; } = 0.5f;

    /// <summary>
    /// How much of the energy it could otherwise hold a sabpole has no room for with a stomach of size 1, as a fraction. A stomach twice as big takes twice as much.
    /// </summary>
    [Rule("Corpses and meat", Max = 0.6f)]
    public float StomachStorageShare { get; set; } = 0.5f;

    /// <summary>
    /// How big a stomach has to be to halve how fast its sabpole eats plants.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float PlantEatingHalvingStomach { get; set; } = 0.365f;

    /// <summary>
    /// How sharply that gets worse as a stomach grows. How many times it's halved goes by how many times as big as that it is, to the power of this. At 3, a stomach twice as big halves it 8 times.
    /// </summary>
    /// <remarks>
    /// So that there's a clear way to go from a new stomach, which is only in the way a little: either grow it, and live on meat, or shrink it until it stops working, and live on plants.
    /// </remarks>
    [Rule("Corpses and meat", Min = 1, Max = 10)]
    public float StomachPlantEatingExponent { get; set; } = 3;

    /// <summary>
    /// How much more mass a sabpole has with a stomach of size 1 that's full, as a fraction.
    /// </summary>
    [Rule("Corpses and meat")]
    public float FullStomachMass { get; set; } = 0.5f;

    /// <summary>
    /// How much energy a sabpole can get a second from what's in its stomach at a <see cref="StomachOrgan.DigestionSpeed"/> of 1 and in perfect health, per unit of body area.
    /// </summary>
    /// <remarks>
    /// Much faster than nearly any of them spend it, which is about 0.002 on average and hardly ever over 0.005, so one with anything in its stomach stays full of energy unless it's exerting itself unusually hard.
    /// It's how fast energy comes out rather than how fast meat is used up, so when that gives less, because it's good at eating plants, its stomach empties sooner instead.
    /// </remarks>
    [Rule("Corpses and meat")]
    public float DigestedEnergyPerArea { get; set; } = 0.04f;

    /// <summary>
    /// How much <see cref="SabpoleBody.PlantEatingEfficiency"/> it takes to halve how much energy a sabpole gets out of what it digests.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.1f)]
    public float DigestionHalvingPlantEating { get; set; } = 5;

    /// <summary>
    /// How much having a small stomach adds to the cost of staying alive, for how big it is, as a fraction of what only being alive costs.
    /// </summary>
    [Rule("Energy and aging")]
    public float StomachUpkeep { get; set; } = 0.1f;

    /// <summary>
    /// About how big a stomach has to be to get a lot dearer, in the same way as <see cref="Brains.BrainSettings.SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepStomach { get; set; } = 1;

    /// <summary>
    /// How much being able to digest adds to the cost of staying alive, per unit of <see cref="StomachOrgan.DigestionSpeed"/>, as a fraction of what only being alive costs.
    /// </summary>
    [Rule("Energy and aging")]
    public float DigestionUpkeep { get; set; } = 0.05f;

    /// <summary>
    /// About how fast digestion has to be to get a lot dearer, in the same way.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepDigestion { get; set; } = 2;
}