using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// Mating, pregnancy and birth.
/// </summary>
[Settings]
public sealed class ReproductionSettings
{
    /// <summary>
    /// How near its adult size a sabpole has to be, as a fraction of it, to count as full grown and
    /// be able to mate.
    /// </summary>
    [Rule("Mating", Max = 0.99f)]
    public float AdulthoodFraction { get; set; } = 0.95f;

    /// <summary>
    /// How long after trying to father a sabpole has to wait before it can try to father again, in
    /// seconds.
    /// </summary>
    [Rule("Mating")]
    public float FatheringCooldown { get; set; } = 5;

    /// <summary>
    /// How long after giving birth a sabpole has to wait before it can try to mate again in either
    /// role, in seconds.
    /// </summary>
    [Rule("Mating")]
    public float CooldownAfterBirth { get; set; } = 15;

    /// <summary>
    /// How long after deciding whether to mate a sabpole has to wait before it can decide again, in seconds,
    /// whether it tried or not. Longer for fathering if it tried that: see <see cref="FatheringCooldown"/>.
    /// </summary>
    [Rule("Mating")]
    public float MatingDecisionInterval { get; set; } = 1;

    /// <summary>
    /// How long how a sabpole feels about its last try at mating takes to fade, in seconds: the time constant
    /// of an exponential decay. See <see cref="MatingReceptor"/>.
    /// </summary>
    [Rule("Mating", Min = 0.001f)]
    public float MatingFeelingMemory { get; set; } = 1;

    /// <summary>
    /// How much more swimming, stopping and turning cost a sabpole that's as willing as can be to both father and mother, as a
    /// fraction. Less willingness costs proportionally less, and one that isn't doing any of those pays nothing for it.
    /// </summary>
    [Rule("Mating")]
    public float MatingWillingnessCost { get; set; } = 0.1f;

    /// <summary>
    /// What mating costs each of a pair, as a fraction of its own capacity, when it works.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float MatingCostFraction { get; set; } = 0.03f;

    /// <summary>
    /// What trying to mate costs when nothing comes of it, as for <see cref="MatingCostFraction"/>.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float FailedMatingCostFraction { get; set; } = 0.01f;

    /// <summary>
    /// How much faster two sabpoles move apart after mating that worked, in world units per second between
    /// them.
    /// </summary>
    /// <remarks>
    /// With <see cref="WaterDrag"/> at 1, they get about as many units further apart as this.
    /// </remarks>
    [Rule("Mating")]
    public float MatingPush { get; set; } = 3;

    /// <summary>
    /// How much faster two sabpoles move apart after either tried to mate and nothing came of it, as for
    /// <see cref="MatingPush"/>.
    /// </summary>
    [Rule("Mating")]
    public float FailedMatingPush { get; set; } = 8;

    /// <summary>
    /// The <see cref="SabpoleBody.HalfFertileDistance"/> that founders have: how genetically different a father has to be from one for them to be fertile only half the time. It's a gene, so
    /// it drifts from there, slowly. Changing it only makes a difference to founders still to come.
    /// </summary>
    [Rule("Mating", Min = 0.02f, Max = 2)]
    public float FoundersHalfFertileDistance { get; set; } = 0.3f;

    /// <summary>
    /// How suddenly fertility falls off as two sabpoles get more genetically different, around the mother's <see cref="SabpoleBody.HalfFertileDistance"/>. The higher it is, the more fertile
    /// those less different than that are, and the less fertile those more different.
    /// </summary>
    /// <remarks>
    /// At 16, those nine tenths as different as that are infertile 12% of the time, and those a tenth more different than that 96%. At 4, it would be 37% and 64%.
    /// </remarks>
    [Rule("Mating", Min = 0.1f, Max = 20)]
    public float FertilitySteepness { get; set; } = 16;

    /// <summary>
    /// How much less likely a sabpole is to try to mother with one it's less likely to be fertile with. At 1, it's put off as often
    /// as they'd be infertile, and at 0, never.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float DistantMotheringReluctance { get; set; } = 1;

    /// <summary>
    /// How long a pregnancy lasts, in seconds, per unit of body area the child is born with. On top of that
    /// goes <see cref="PregnancySecondsPerPart"/>.
    /// </summary>
    /// <remarks>
    /// So about eight seconds for a founder's child, if there's nothing else to it.
    /// </remarks>
    [Rule("Pregnancy and birth", Min = 0.001f)]
    public float PregnancySecondsPerArea { get; set; } = 3.8f;

    /// <summary>
    /// How much longer a pregnancy lasts, in seconds, for each part the child has, however big it is: each
    /// hidden neuron, eye's rods and cone, and having muscles and having a tail. What eyes have counts for more the
    /// more eyes there are: see <see cref="EyeCostGrowth"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnancySecondsPerPart { get; set; } = 0.19f;

    /// <summary>
    /// How much of what a child could spend on exerting itself carrying it costs its mother, on top of what
    /// it would cost it to be alive: see <see cref="Pregnancy"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float CarriedExertion { get; set; } = 0.25f;

    /// <summary>
    /// How much more growing and carrying a child costs its mother, as a fraction, per unit of how different
    /// they are on average: see <see cref="GeneticDistance"/>.
    /// </summary>
    /// <remarks>
    /// Small: a child is seldom more than a tenth different from its mother.
    /// </remarks>
    [Rule("Pregnancy and birth")]
    public float DistantChildPremium { get; set; } = 1;

    /// <summary>
    /// How much less energy a child gets from its mother, as a fraction, per unit of how different they are on average: see
    /// <see cref="GeneticDistance"/>. She gives as much as ever, and what doesn't get to the child goes into the ground. One
    /// that's different enough gets nothing, and doesn't live.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float DistantChildWeakness { get; set; } = 2;

    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over. On top of that goes <see cref="BirthCostPerPart"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float BirthCostPerArea { get; set; } = 0.2f;

    /// <summary>
    /// How much more giving birth costs the mother for each part the child has, however big it is, counted as
    /// they are for <see cref="PregnancySecondsPerPart"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float BirthCostPerPart { get; set; } = 0.043f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity, if its mother has that much to
    /// give it. How full a founder is too.
    /// </summary>
    /// <remarks>
    /// A mother gives all she has if it takes that, and dies of it. So a child nearly as big as its mother is
    /// likely to kill her, which is what makes being born smaller worthwhile.
    /// </remarks>
    [Rule("Pregnancy and birth", Min = 0.01f, Max = 1)]
    public float NewbornEnergyFraction { get; set; } = 1;

    /// <summary>
    /// How much extra energy a pregnant sabpole can hold, as a fraction of what giving birth would cost her if she
    /// hadn't aged at all, filling the child with energy included: see <see cref="Pregnancy.ExtraCapacity"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnantCapacityFraction { get; set; } = 0.8f;

    /// <summary>
    /// How full of energy a mother has to be going to be after giving birth, for her not to wait, as a fraction of what she can hold when she isn't pregnant. That's
    /// after filling the child too. With less, the child grows slower, and isn't born until
    /// <see cref="PregnancyPatienceFraction"/> runs out.
    /// </summary>
    [Rule("Pregnancy and birth", Max = 1)]
    public float EnergyAfterBirth { get; set; } = 0.5f;

    /// <summary>
    /// How much longer than it should take a mother without enough energy to give birth can make a pregnancy last, as a fraction of how long it should.
    /// At 1, up to twice as long. She gets steadily worse at holding it back, and then the child is born whatever that does to her. At 0 she never holds it
    /// back at all.
    /// </summary>
    [Rule("Pregnancy and birth", Max = 10)]
    public float PregnancyPatienceFraction { get; set; } = 1;
}
