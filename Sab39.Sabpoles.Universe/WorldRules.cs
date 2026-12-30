namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The rules of the world itself, whatever lives in it.
/// </summary>
[Settings]
public sealed class WorldRules
{
    /// <summary>
    /// The hue plants are, in degrees round the colour wheel: the green they are drawn in, and what
    /// eyes are tuned to.
    /// </summary>
    [Rule("Plants", Max = 360)]
    public float PlantHue { get; set; } = 101;

    /// <summary>
    /// How strongly the water slows moving and turning, as the fraction of speed lost per second.
    /// </summary>
    /// <remarks>
    /// A sabpole's top speed is its thrust's acceleration divided by this.
    /// </remarks>
    [Rule("Swimming")]
    public float WaterDrag { get; set; } = 1;

    /// <summary>
    /// How strongly the water slows turning, as the fraction of turning speed lost per second.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="WaterDrag"/>, and high enough that the tail swinging a sabpole
    /// round settles with only a slight overshoot rather than wagging back and forth.
    /// </remarks>
    [Rule("Swimming")]
    public float TurnDrag { get; set; } = 5;

    /// <summary>
    /// How plentiful energy is: everything that costs energy costs this many times less. That's the same as plants,
    /// and what a sabpole can hold, being worth this many times more. It makes no difference to how fast anything ages.
    /// </summary>
    /// <remarks>
    /// One knob for how easy it is to live, without changing what costs more than what. It's done by costs so that
    /// changing it in a running world doesn't change how full anything already is.
    /// </remarks>
    [Rule("Energy and aging", Min = 0.001f)]
    public float EnergyMultiplier { get; set; } = 1.5f;

    /// <summary>
    /// How big each square of the world's grid is, in world units. Everything that needs finding by
    /// where it is - plants, sabpoles, nourishment - is kept by square.
    /// </summary>
    [Rule("Nourishment", Min = 5, Max = 100, IsFixedOnceBuilt = true)]
    public float GridSquareSize { get; set; } = 10;

    /// <summary>
    /// How much energy a fresh plant holds per unit of its area. A dying one holds less, in
    /// proportion to how fresh it still is.
    /// </summary>
    /// <remarks>
    /// So a plant of radius 1 holds 10, as the fixed-size plants before growing ones did.
    /// </remarks>
    [Rule("Plants", Min = 0.001f)]
    public float PlantEnergyPerArea { get; set; } = 10 / float.Pi;

    /// <summary>
    /// How much area a plant gains per second while it's growing.
    /// </summary>
    /// <remarks>
    /// Constant in area, so radius grows as the square root of time.
    /// </remarks>
    [Rule("Plants")]
    public float PlantGrowthPerSecond { get; set; } = 0.18f;

    /// <summary>
    /// How big a newly sprouted plant is.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float SeedlingRadius { get; set; } = 0.3f;

    /// <summary>
    /// How often seedlings sprout: tries per second, per unit of fully fertile ground, anywhere the
    /// ground is fertile whether or not any plant is near.
    /// </summary>
    /// <remarks>
    /// Each try is somewhere picked in proportion to how fertile the ground is, takes root as often
    /// as the ground there isn't crowded, and fails if a plant is already there or the ground can't
    /// spare <see cref="SeedlingNourishment"/> and <see cref="SeedlingReserve"/>. Slowed as the
    /// world fills towards <see cref="PlantCap"/>. So a fully fertile square tries at a seedling
    /// about every two seconds.
    /// </remarks>
    [Rule("Plants")]
    public float SeedlingsPerFertileArea { get; set; } = 0.006f;

    /// <summary>
    /// How many plants the world can hold. A soft cap: sprouting slows by the square of how full
    /// the world is, so it hardly bites until well past half full, and stops altogether here.
    /// </summary>
    [Rule("Plants", Min = 1)]
    public int PlantCap { get; set; } = 3000;

    /// <summary>
    /// The fraction of each square's nourishment that fades away each second.
    /// </summary>
    [Rule("Nourishment", Max = 1)]
    public float NourishmentFadePerSecond { get; set; } = 1 / 60f;

    /// <summary>
    /// How quickly nourishment spreads out to the squares round it: the fraction of the difference
    /// between a square and the average of its four neighbours that goes per second, smoothing what's
    /// left in one place into a hill around it.
    /// </summary>
    [Rule("Nourishment")]
    public float NourishmentBlendPerSecond { get; set; } = 1;

    /// <summary>
    /// How much nourishment in a square makes the ground there fertile: at this much it's 63%
    /// fertile, rising towards fully fertile with more. Eating a unit of plant area leaves a unit of
    /// it.
    /// </summary>
    [Rule("Nourishment", Min = 0.001f)]
    public float FertileNourishment { get; set; } = 3;

    /// <summary>
    /// How much nourishment a sabpole leaves just by being somewhere, per unit of its body area per
    /// second.
    /// </summary>
    /// <remarks>
    /// Tiny: one that's 4 across the middle leaves less than a hundredth of a unit a second.
    /// </remarks>
    [Rule("Nourishment")]
    public float PresenceNourishmentPerArea { get; set; } = 0.0005f;

    /// <summary>
    /// How much nourishment a sabpole leaves where it dies, per unit of its body area.
    /// </summary>
    /// <remarks>
    /// A lot: a dead adult with a radius of 4 leaves fifty or so, enough to make the ground round it thoroughly
    /// fertile for a while, so a die-off seeds the regrowth that comes after it.
    /// </remarks>
    [Rule("Nourishment")]
    public float DeathNourishmentPerArea { get; set; } = 1;

    /// <summary>
    /// How much nourishment a seedling uses up from the square it takes root in.
    /// </summary>
    [Rule("Nourishment")]
    public float SeedlingNourishment { get; set; } = 1;

    /// <summary>
    /// How much more nourishment than <see cref="SeedlingNourishment"/> a square has to hold for a
    /// seedling to take root there, so that it has something to grow on.
    /// </summary>
    [Rule("Nourishment")]
    public float SeedlingReserve { get; set; } = 0.5f;

    /// <summary>
    /// How much nourishment a plant uses up from the square under it, per unit of area it grows,
    /// while it's tiny.
    /// </summary>
    /// <remarks>
    /// Rising with size: see <see cref="GrowthCostDoublingArea"/>. A plant whose square can't pay for
    /// a step of growth stops growing for good, so how much nourishment there is sets how big plants
    /// get.
    /// </remarks>
    [Rule("Nourishment")]
    public float GrowthNourishmentPerArea { get; set; } = 0.15f;

    /// <summary>
    /// How much area a plant has when growing costs twice what it costs a seedling, and three times
    /// at twice this, and so on: growing costs <see cref="GrowthNourishmentPerArea"/> times one plus
    /// the plant's area over this.
    /// </summary>
    [Rule("Nourishment", Min = 0.001f)]
    public float GrowthCostDoublingArea { get; set; } = 3;

    /// <summary>
    /// How long a plant takes to die once it stops growing, in seconds: it fades from fresh to
    /// nothing over this long, then goes.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float PlantDyingTime { get; set; } = 30;

    /// <summary>
    /// How much nourishment a plant gives back to the square under it as it dies, per unit of its
    /// area, spread over its dying.
    /// </summary>
    [Rule("Nourishment")]
    public float DyingNourishmentPerArea { get; set; } = 1;

    /// <summary>
    /// How near a plant has to be, centre to centre, to crowd the ground and make it less fertile.
    /// </summary>
    /// <remarks>
    /// What bounds how thickly plants grow on fertile ground: raise it for fewer, sparser plants.
    /// </remarks>
    [Rule("Plants")]
    public float CrowdingReach { get; set; } = 4;

    /// <summary>
    /// How many plants within <see cref="CrowdingReach"/> make the ground not fertile at all. Fewer
    /// take fertility away as the square of what's left: one leaves 44% of it, two 11%.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float FullyCrowdedNeighbours { get; set; } = 3;

    /// <summary>
    /// How many sabpoles the world has to reach before it stops founding them and dropping
    /// nourishment, and is left to itself.
    /// </summary>
    [Rule("Founders and drops")]
    public int StartingPopulation { get; set; } = 30;

    /// <summary>
    /// How few sabpoles there have to be for drops of nourishment to start again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    [Rule("Founders and drops")]
    public int RenourishingPopulation { get; set; } = 15;

    /// <summary>
    /// How few sabpoles there have to be for founders to start being spawned again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    [Rule("Founders and drops")]
    public int RefoundingPopulation { get; set; } = 10;

    /// <summary>
    /// Whether drops of nourishment and founders fade out as the population grows, and back in as it shrinks,
    /// rather than stopping and starting at <see cref="StartingPopulation"/>,
    /// <see cref="RenourishingPopulation"/> and <see cref="RefoundingPopulation"/>.
    /// </summary>
    /// <remarks>
    /// They come at their full rate up to one population and not at all from another, and in between slow
    /// down evenly from the one to the other.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundingFades { get; set; } = true;

    /// <summary>
    /// The most sabpoles there can be for founders to come at their full rate, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int FullFoundingPopulation { get; set; } = 20;

    /// <summary>
    /// How many sabpoles there have to be for no founders to come at all, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int NoFoundingPopulation { get; set; } = 175;

    /// <summary>
    /// The most sabpoles there can be for drops of nourishment to come at their full rate, if
    /// <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int FullDroppingPopulation { get; set; } = 10;

    /// <summary>
    /// How many sabpoles there have to be for no nourishment to drop at all, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int NoDroppingPopulation { get; set; } = 80;

    /// <summary>
    /// How many founders are spawned into a thicket at once.
    /// </summary>
    [Rule("Founders and drops")]
    public int FounderBatch { get; set; } = 1;

    /// <summary>
    /// How long, at least, between batches of founders, in seconds.
    /// </summary>
    [Rule("Founders and drops")]
    public float FounderBatchInterval { get; set; } = 1;

    /// <summary>
    /// How much fresh plant area there has to be within <see cref="ThicketReach"/> of somewhere for
    /// it to count as a thicket that can feed a batch of founders. A dying plant counts for its area
    /// times how fresh it still is.
    /// </summary>
    [Rule("Founders and drops")]
    public float ThicketArea { get; set; } = 10;

    /// <summary>
    /// Whether founders are spawned into the best thicket there is, rather than into any of them,
    /// picked at random.
    /// </summary>
    /// <remarks>
    /// The best stays the best for a while, so batches tend to land in the same place.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundersPickBestThicket { get; set; }

    /// <summary>
    /// How far round somewhere counts towards whether it's a thicket.
    /// </summary>
    [Rule("Founders and drops")]
    public float ThicketReach { get; set; } = 15;

    /// <summary>
    /// How far founders are spawned from any sabpole already alive, at least, so they don't compete
    /// for food others are already eating.
    /// </summary>
    [Rule("Founders and drops")]
    public float FounderClearance { get; set; }

    /// <summary>
    /// How hard to push a population back towards being in range, by making energy scarcer when it's heading for too many
    /// sabpoles and more plentiful when it's heading for too few. At 0, not at all. At 1, energy is half as plentiful when
    /// it's heading for twice too many, and at 2, a quarter.
    /// </summary>
    [Rule("Balancing the population", Max = 10)]
    public float BalancingStrength { get; set; } = 2;

    /// <summary>
    /// Whether to leave a world alone until its population is first heading for more than <see cref="BalancingMostPopulation"/>. From then
    /// on, it's balanced both ways.
    /// </summary>
    /// <remarks>
    /// What holds a new world back is mostly sabpoles not meeting, which more energy doesn't do much for, except to make it boom faster once they do.
    /// </remarks>
    [Rule("Balancing the population")]
    public bool BalancingAwaitsBoom { get; set; } = true;

    /// <summary>
    /// The fewest sabpoles that count as in range, for <see cref="BalancingStrength"/>.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public int BalancingLeastPopulation { get; set; } = 250;

    /// <summary>
    /// The most sabpoles that count as in range, for <see cref="BalancingStrength"/>.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public int BalancingMostPopulation { get; set; } = 400;

    /// <summary>
    /// How far ahead to look for where the population is heading, in seconds, if it goes on growing or shrinking as fast as
    /// it lately has. At 0, only how many there are now counts.
    /// </summary>
    [Rule("Balancing the population", Max = 3600)]
    public float BalancingLookAhead { get; set; } = 600;

    /// <summary>
    /// How long how fast the population is growing is averaged over, in seconds: the time constant of an exponential moving
    /// average.
    /// </summary>
    [Rule("Balancing the population", Min = 0.1f)]
    public float BalancingSmoothing { get; set; } = 120;

    /// <summary>
    /// How long a slower push takes to build up while the population goes on heading out of range, in seconds: the time it
    /// takes to double what everything costs while it's heading for twice too many sabpoles, or halve it for half as many as
    /// there should be. It stays as it is while the population is heading for somewhere in range, and while founders are coming.
    /// If it was making energy scarcer and the population is heading for too few, or more plentiful and it's heading for too many, it eases off
    /// instead: see <see cref="BalancingEasingOffTime"/>. At 0, there isn't one.
    /// </summary>
    /// <remarks>
    /// On top of what <see cref="BalancingStrength"/> does straight away, but only if that isn't 0.
    /// </remarks>
    [Rule("Balancing the population")]
    public float BalancingBuildUpTime { get; set; } = 1500;

    /// <summary>
    /// How long that slower push takes to ease off, in seconds, when it's pulling the opposite way from the push that's made straight away. It's
    /// measured as <see cref="BalancingBuildUpTime"/> is: the time it takes to double or halve what everything costs while the population is heading
    /// for twice too many or half as many as there should be.
    /// </summary>
    /// <remarks>
    /// Shorter than that, since pulling opposite ways most likely means that a boom or a crash has started.
    /// </remarks>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingEasingOffTime { get; set; } = 300;

    /// <summary>
    /// The most that balancing can do: how many times scarcer or more plentiful it can make energy.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingLimit { get; set; } = 10;

    /// <summary>
    /// How fast the steady part of the current flows, the same everywhere, in world units per second.
    /// </summary>
    [Rule("Currents")]
    public float CurrentSpeed { get; set; } = 1;

    /// <summary>
    /// Which way the steady part of the current flows, in degrees clockwise from the right of the
    /// screen: a bit north of west.
    /// </summary>
    [Rule("Currents", Max = 360)]
    public float CurrentDirection { get; set; } = 202.5f;

    /// <summary>
    /// How fast the part of the current that varies from place to place and over time flows, on
    /// average, in world units per second.
    /// </summary>
    [Rule("Currents")]
    public float CurrentVariation { get; set; } = 2.5f;

    /// <summary>
    /// About how long the varying part of the current takes to change completely, in seconds.
    /// </summary>
    [Rule("Currents", Min = 0.01f)]
    public float CurrentPeriod { get; set; } = 220;

    /// <summary>
    /// The most mass, which is to say body area, that the current carries along at its full speed.
    /// Anything heavier drifts more slowly in inverse proportion.
    /// </summary>
    [Rule("Currents")]
    public float CurrentMass { get; set; } = 2;

    /// <summary>
    /// How much plants block the current where they grow: the fraction of its speed it loses is this times the fraction of
    /// the ground they cover there. At 1, water over ground that's a quarter covered is a quarter slower. At 0, they don't
    /// block it at all.
    /// </summary>
    /// <remarks>
    /// So sabpoles aren't swept off food as easily.
    /// </remarks>
    [Rule("Currents")]
    public float PlantBlocking { get; set; } = 1.5f;

    /// <summary>
    /// The least time, in seconds, from one drop of nourishment landing somewhere at random to the
    /// next, while the world is dropping. The first lands at once.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinInterval { get; set; } = 1;

    /// <summary>
    /// The most time from one drop of nourishment to the next: see
    /// <see cref="NourishmentDropMinInterval"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxInterval { get; set; } = 3;

    /// <summary>
    /// The least nourishment a drop leaves in the square it's centred on. Squares round it get less,
    /// as a bell curve.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinPeak { get; set; } = 6;

    /// <summary>
    /// The most nourishment a drop leaves in the square it's centred on: see
    /// <see cref="NourishmentDropMinPeak"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxPeak { get; set; } = 20;

    /// <summary>
    /// The least far a drop of nourishment reaches: the standard deviation of its bell curve, in world
    /// units.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMinSpread { get; set; } = 8;

    /// <summary>
    /// The furthest a drop of nourishment reaches: see <see cref="NourishmentDropMinSpread"/>.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMaxSpread { get; set; } = 30;
}
