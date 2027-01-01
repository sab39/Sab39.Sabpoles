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
    /// How much there is to get out of the corpse of a sabpole that died with no energy left, as how many times what it could hold when it wasn't pregnant.
    /// </summary>
    /// <remarks>
    /// By how much it could hold, so that carnivores are worth less than herbivores: see <see cref="StomachStorageShare"/>. <see cref="WorldRules.EnergyMultiplier"/> applies to
    /// this as it does to plants, so what it really comes to is much less.
    /// </remarks>
    [Rule("Corpses and meat")]
    public float CorpseSustenance { get; set; } = 10;

    /// <summary>
    /// How much more there is for each unit of energy it still had.
    /// </summary>
    [Rule("Corpses and meat")]
    public float CorpseEnergySustenance { get; set; } = 10;

    /// <summary>
    /// How much of the nourishment a corpse would have left by decaying it leaves by being eaten, as a fraction.
    /// </summary>
    [Rule("Corpses and meat", Max = 1)]
    public float EatenMeatNourishment { get; set; } = 0.5f;

    /// <summary>
    /// How much a stomach of size 1 holds, per unit of body area, in the same units as <see cref="Corpse.Sustenance"/>.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float StomachCapacityPerArea { get; set; } = 8;

    /// <summary>
    /// How much of the energy it could otherwise hold a sabpole has no room for with a stomach of size 1, as a fraction. A stomach twice as big takes twice as much.
    /// </summary>
    [Rule("Corpses and meat", Max = 0.6f)]
    public float StomachStorageShare { get; set; } = 0.5f;

    /// <summary>
    /// How big a stomach has to be to halve how fast its sabpole eats plants. One twice as big halves it again.
    /// </summary>
    /// <remarks>
    /// So that a stomach does more harm than good to anything that doesn't use it.
    /// </remarks>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float PlantEatingHalvingStomach { get; set; } = 0.5f;

    /// <summary>
    /// How much more mass a sabpole has with a stomach of size 1 that's full, as a fraction.
    /// </summary>
    [Rule("Corpses and meat")]
    public float FullStomachMass { get; set; } = 0.5f;

    /// <summary>
    /// How much a sabpole digests a second at a <see cref="StomachOrgan.DigestionSpeed"/> of 1, per unit of body area, in the same units as <see cref="Corpse.Sustenance"/>.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.001f)]
    public float DigestionPerArea { get; set; } = 0.1f;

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