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
    /// How rich the corpse is of a sabpole that died with no energy left, if it could hold the usual amount for its size. One that could hold more or less leaves a proportionally richer or poorer one.
    /// </summary>
    [Rule("Corpses and meat")]
    public float CorpseRichness { get; set; } = 1;

    /// <summary>
    /// How much richer it is for as much energy as the usual amount it could hold for its size. Less energy makes it proportionally less richer.
    /// </summary>
    [Rule("Corpses and meat")]
    public float CorpseEnergyRichness { get; set; } = 1;

    /// <summary>
    /// How much bigger than the smallest there can be a stomach has to be to halve how rich its sabpole's corpse is. Twice as much bigger quarters it, and so on. That's so of
    /// what it gets for the energy it still had, too.
    /// </summary>
    /// <remarks>
    /// So that those living on meat can't live on each other, and need others that live on plants. At 0.08, one always gives less energy than it was born with.
    /// </remarks>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float CorpseHalvingStomach { get; set; } = 0.08f;

    /// <summary>
    /// How much each unit of area eaten of a corpse with a <see cref="Corpse.Richness"/> of 1 puts in a stomach, before how plentiful energy is: see <see cref="WorldRules.EnergyMultiplier"/>. 1 is what fills one of size 1 for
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
    public float StomachEnergy { get; set; } = 3.5f;

    /// <summary>
    /// How much of the nourishment a corpse would have left by decaying it leaves by being eaten, as a fraction.
    /// </summary>
    [Rule("Corpses and meat", Max = 1)]
    public float EatenMeatNourishment { get; set; } = 0.5f;

    /// <summary>
    /// How big a stomach has to be to halve how fast its sabpole eats plants.
    /// </summary>
    /// <remarks>
    /// Much smaller than any can be, so that having one at all rules out living on plants. Otherwise those that used to live on meat can go back to plants with a small one, and hardly be any worse off for it.
    /// </remarks>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float PlantEatingHalvingStomach { get; set; } = 0.05f;

    /// <summary>
    /// How sharply that gets worse as a stomach grows. How many times it's halved goes by how many times as big as that it is, to the power of this. At 3, a stomach twice as big halves it 8 times.
    /// </summary>
    /// <remarks>
    /// This only matters if <see cref="PlantEatingHalvingStomach"/> is big enough for some stomachs to leave any at all.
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
    /// Not quite as fast as they usually spend it, which is about 0.0035 to 0.0055 over their lives, so even with plenty in its stomach one slowly runs down, until it falls asleep: see <see cref="Sleep.SleepSettings"/>.
    /// It's how fast energy comes out rather than how fast meat is used up, so when that gives less, because it's good at eating plants, its stomach empties sooner instead.
    /// </remarks>
    [Rule("Corpses and meat")]
    public float DigestedEnergyPerArea { get; set; } = 0.005f;

    /// <summary>
    /// How much <see cref="SabpoleBody.PlantEatingEfficiency"/> it takes to halve how much energy a sabpole gets out of what it digests.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.1f)]
    public float DigestionHalvingPlantEating { get; set; } = 5;

    /// <summary>
    /// How big a stomach has to be to get half of the energy it could out of what it digests. At 0, how big it is makes no difference.
    /// </summary>
    [Rule("Corpses and meat", Max = 2)]
    public float HalfDigestingStomach { get; set; } = 0.5f;

    /// <summary>
    /// How suddenly that gets better as a stomach grows, around <see cref="HalfDigestingStomach"/>. The higher it is, the less use smaller ones are, and the nearer bigger ones get to all of it.
    /// </summary>
    [Rule("Corpses and meat", Min = 1, Max = 20)]
    public float StomachDigestionExponent { get; set; } = 10;

    /// <summary>
    /// The <see cref="StomachOrgan.Size"/> of a newly evolved stomach.
    /// </summary>
    [Rule("Corpses and meat", Min = StomachOrgan.Smallest, Max = 1.5f)]
    public float NewStomachSize { get; set; } = 0.55f;

    /// <summary>
    /// How genetically different two sabpoles are for having stomachs of different sizes, if one's is bigger than the other's by 1, and in proportion if it's by less: see <see cref="GeneticDistance"/>. Not having one
    /// counts as having the smallest there can be, and which mutations they got them from makes no difference.
    /// </summary>
    /// <remarks>
    /// So that those living on meat and those living on plants can gradually come to be unable to breed with each other.
    /// </remarks>
    [Rule("Mating", Max = 5)]
    public float StomachSizeDistance { get; set; } = 0.6f;

    /// <summary>
    /// How big a stomach counts as at most for <see cref="StomachSizeDistance"/>, so that any two bigger than this count as the same.
    /// </summary>
    /// <remarks>
    /// Since those all live on meat in the same way.
    /// </remarks>
    [Rule("Mating", Min = StomachOrgan.Smallest, Max = 1.5f)]
    public float MostDistantStomach { get; set; } = 0.5f;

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