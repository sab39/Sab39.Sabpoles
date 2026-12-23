namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The rules of the world: the numbers to tweak to see what it does.
/// </summary>
/// <remarks>
/// Energy is measured so that a full sabpole holds one unit per unit of body area. Everything that
/// costs energy is in those units, so most of what is here reads as a fraction of a sabpole.
///
/// Settable, so a run can be made with different rules without rebuilding: set them before the
/// session starts, since a world reads some of them only as it's built. A rule defined in terms of
/// another follows it rather than being settable itself.
/// </remarks>
public static class WorldRules
{
    /// <summary>
    /// How fast founders and newborns start out moving, in world units per second: as fast as the
    /// classic founders cruise.
    /// </summary>
    /// <remarks>
    /// Slow, so that a sabpole tends to stay in one area, which gives populations in different
    /// places the chance to drift apart.
    /// </remarks>
    public static float StartingSwimSpeed { get; set; } = 5;

    /// <summary>
    /// The hue plants are, in degrees round the colour wheel: the green they are drawn in, and what
    /// eyes are tuned to.
    /// </summary>
    public static float PlantHue { get; set; } = 101;

    /// <summary>
    /// How strongly the water slows moving and turning, as the fraction of speed lost per second.
    /// </summary>
    /// <remarks>
    /// A sabpole's top speed is its thrust's acceleration divided by this.
    /// </remarks>
    public static float WaterDrag { get; set; } = 1;

    /// <summary>
    /// How hard full thrust accelerates a sabpole forward, in world units per second squared,
    /// whatever its size.
    /// </summary>
    public static float MaxSwimAcceleration { get; set; } = 30;

    /// <summary>
    /// How fast a full turn output asks a sabpole to turn, in radians per second. The turn output
    /// sets the turning speed it aims for, not how hard it pushes.
    /// </summary>
    public static float MaxTurnSpeed { get; set; } = 3;

    /// <summary>
    /// How quickly a sabpole closes the gap between how fast it is turning and how fast it wants
    /// to, in seconds: it pushes as if to get there in this long, as far as its tail allows.
    /// </summary>
    public static float TurnResponseTime { get; set; } = 0.1f;

    /// <summary>
    /// The hardest a sabpole can push its turning, in radians per second squared, per unit of
    /// <see cref="Genes.TailLength"/>.
    /// </summary>
    public static float MaxTurnAcceleration { get; set; } = 10;

    /// <summary>
    /// How strongly the water slows turning, as the fraction of turning speed lost per second.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="WaterDrag"/>, and high enough that the tail swinging a sabpole
    /// round settles with only a slight overshoot rather than wagging back and forth.
    /// </remarks>
    public static float TurnDrag { get; set; } = 5;

    /// <summary>
    /// How strongly the tail's drag turns a sabpole to face the way it is moving, in radians per
    /// second squared per unit of sideways speed, per unit of <see cref="Genes.TailLength"/>.
    /// </summary>
    /// <remarks>
    /// Sideways speed being speed times the sine of the angle between facing and moving, so a
    /// sabpole knocked side-on at full speed swings round hard, and one barely drifting barely
    /// turns.
    /// </remarks>
    public static float TailStabilityPerLength { get; set; } = 0.5f;

    /// <summary>
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    public static float EnergyPerArea { get; set; } = 1;

    // What existing costs goes by exertion: almost nothing for only being alive, and most of it for
    // swimming, turning and thinking. Calibrated so that between them they cost the classic founders
    // about a hundredth of their capacity a second.

    /// <summary>
    /// How much energy only being alive costs, doing nothing, per unit of body area per second.
    /// </summary>
    /// <remarks>
    /// Almost nothing: a full sabpole that did nothing at all would last over an hour.
    /// </remarks>
    public static float RestingCostPerArea { get; set; } = EnergyPerArea / 4800;

    /// <summary>
    /// How much energy a brain's neurons changing costs, per unit of body area, per unit of change in
    /// what one of them outputs. An input counts as if it were squashed as the rest are.
    /// </summary>
    public static float ThinkingCostPerArea { get; set; } = 0.0009f;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    public static float SwimmingCostPerArea { get; set; } = EnergyPerArea / 48;

    /// <summary>
    /// How much energy turning costs, per unit of body area per second, when pushing at
    /// <see cref="MaxTurnAcceleration"/>. Pushing less hard costs proportionally less, so turning
    /// steadily costs only what holding the turn against the water takes.
    /// </summary>
    public static float TurnCostPerArea => SwimmingCostPerArea / 8;

    /// <summary>
    /// How much having a tail adds to the cost of staying alive, per unit of body area per second,
    /// per unit of <see cref="Genes.TailLength"/>: it's more body to keep.
    /// </summary>
    public static float TailUpkeepPerArea => RestingCostPerArea * 0.2f;

    /// <summary>
    /// How much being able to eat adds to the cost of staying alive, per unit of body area per
    /// second, per unit of <see cref="Genes.EatingEfficiency"/>.
    /// </summary>
    /// <remarks>
    /// Marginal: a classic founder pays an extra twentieth of what resting costs for it.
    /// </remarks>
    public static float EatingUpkeepPerArea => RestingCostPerArea * 0.00625f;

    /// <summary>
    /// What being ready to eat with nothing to eat costs, per unit of body area per second, per
    /// unit of <see cref="Genes.EatingEfficiency"/>, at full willingness to eat. Less willingness
    /// costs proportionally less, and touching any plant costs nothing.
    /// </summary>
    /// <remarks>
    /// Tiny: a classic founder at average willingness pays an extra fiftieth of what resting costs, away
    /// from food.
    /// </remarks>
    public static float IdleAppetiteCostPerArea => RestingCostPerArea * 0.005f;

    /// <summary>
    /// How much of what a child could spend on exerting itself carrying it costs its mother, on top of what
    /// it would cost it to be alive: see <see cref="Pregnancy"/>.
    /// </summary>
    public static float CarriedExertion { get; set; } = 0.25f;

    /// <summary>
    /// How much more growing and carrying a child costs its mother, as a fraction, per unit of how different
    /// they are on average: see <see cref="Genome.Distance"/>.
    /// </summary>
    /// <remarks>
    /// Small: a child is seldom more than a tenth different from its mother.
    /// </remarks>
    public static float DistantChildPremium { get; set; } = 1;

    /// <summary>
    /// How long a pregnancy lasts, in seconds, per unit of body area the child is born with, for one as
    /// simple as can be. More for a more complex one: see <see cref="ComplexityPerPart"/>.
    /// </summary>
    /// <remarks>
    /// So two or three seconds for a gentle founder's child, and about thirty for a classic one's.
    /// </remarks>
    public static float PregnancySecondsPerArea { get; set; } = 0.9f;

    /// <summary>
    /// How much each part a child has adds to how long it takes to carry and what giving birth to it costs,
    /// as a fraction: see <see cref="Genome.ComplexityFactor"/>.
    /// </summary>
    public static float ComplexityPerPart { get; set; } = 0.1f;

    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    public static float GrowthCostPerArea { get; set; } = 0.25f;

    /// <summary>
    /// How much faster two sabpoles move apart after mating that worked, in world units per second between
    /// them.
    /// </summary>
    /// <remarks>
    /// With <see cref="WaterDrag"/> at 1, they get about as many units further apart as this.
    /// </remarks>
    public static float MatingPush { get; set; } = 5;

    /// <summary>
    /// How much faster two sabpoles move apart after either tried to mate and nothing came of it, as for
    /// <see cref="MatingPush"/>.
    /// </summary>
    public static float FailedMatingPush { get; set; } = 20;

    /// <summary>
    /// What mating costs each of a pair, as a fraction of its own capacity, when it works.
    /// </summary>
    public static float MatingCostFraction { get; set; } = 0.05f;

    /// <summary>
    /// What trying to mate costs when nothing comes of it, as for <see cref="MatingCostFraction"/>.
    /// </summary>
    public static float FailedMatingCostFraction { get; set; } = 0.01f;

    /// <summary>
    /// The chance of a pairing being infertile, per unit of how different the two are on average: see
    /// <see cref="Genome.Distance"/>.
    /// </summary>
    /// <remarks>
    /// Purely probabilistic: nothing is a hard cutoff by itself, though being different enough makes
    /// infertility certain.
    /// </remarks>
    public static float InfertilityPerAverageDifference { get; set; } = 1.3f;

    /// <summary>
    /// How much each trait's dimorphism varies from child to child: the standard deviation of the
    /// noise added to it each time a trait is inherited.
    /// </summary>
    public static float DimorphismSpread { get; set; } = 0.2f;


    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over, for one as simple as can be. More for a more complex one: see
    /// <see cref="ComplexityPerPart"/>.
    /// </summary>
    public static float BirthCostPerArea { get; set; } = 0.2f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity, if its mother has that much to
    /// give it. How full a founder is too.
    /// </summary>
    /// <remarks>
    /// A mother gives all she has if it takes that, and dies of it. So a child nearly as big as its mother is
    /// likely to kill her, which is what makes being born smaller worthwhile.
    /// </remarks>
    public static float NewbornEnergyFraction { get; set; } = 1;

    /// <summary>
    /// How much extra energy a pregnant sabpole can hold, as a fraction of what giving birth will cost her,
    /// filling the child with energy included: see <see cref="Pregnancy.ExtraCapacity"/>.
    /// </summary>
    public static float PregnantCapacityFraction { get; set; } = 0.5f;

    /// <summary>
    /// How big each square of the world's grid is, in world units. Everything that needs finding by
    /// where it is - plants, sabpoles, nourishment - is kept by square.
    /// </summary>
    public static float GridSquareSize { get; set; } = 10;

    /// <summary>
    /// How much energy a fresh plant holds per unit of its area. A dying one holds less, in
    /// proportion to how fresh it still is.
    /// </summary>
    /// <remarks>
    /// So a plant of radius 1 holds 10, as the fixed-size plants before growing ones did.
    /// </remarks>
    public static float PlantEnergyPerArea { get; set; } = 10 / float.Pi;

    /// <summary>
    /// How much area a plant gains per second while it's growing.
    /// </summary>
    /// <remarks>
    /// Constant in area, so radius grows as the square root of time.
    /// </remarks>
    public static float PlantGrowthPerSecond { get; set; } = 0.15f;

    /// <summary>
    /// How big a newly sprouted plant is.
    /// </summary>
    public static float SeedlingRadius { get; set; } = 0.3f;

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
    public static float SeedlingsPerFertileArea { get; set; } = 0.005f;

    /// <summary>
    /// How many plants the world can hold. A soft cap: sprouting slows by the square of how full
    /// the world is, so it hardly bites until well past half full, and stops altogether here.
    /// </summary>
    public static int PlantCap { get; set; } = 3000;

    /// <summary>
    /// The fraction of each square's nourishment that fades away each second.
    /// </summary>
    public static float NourishmentFadePerSecond { get; set; } = 1 / 60f;

    /// <summary>
    /// How quickly nourishment spreads out to the squares round it: the fraction of the difference
    /// between a square and the average of its four neighbours that goes per second, smoothing what's
    /// left in one place into a hill around it.
    /// </summary>
    public static float NourishmentBlendPerSecond { get; set; } = 1;

    /// <summary>
    /// How much nourishment in a square makes the ground there fertile: at this much it's 63%
    /// fertile, rising towards fully fertile with more. Eating a unit of plant area leaves a unit of
    /// it.
    /// </summary>
    public static float FertileNourishment { get; set; } = 3;

    /// <summary>
    /// How much nourishment a sabpole leaves in the ground under it by eating, per unit of plant area
    /// it eats.
    /// </summary>
    /// <remarks>
    /// About what a small plant uses up in growing that much (see
    /// <see cref="GrowthNourishmentPerArea"/>), so that a crowd eating everything that sprouts doesn't
    /// keep the ground under it nourished by that alone.
    /// </remarks>
    public static float EatenNourishmentPerArea { get; set; } = 0.25f;

    /// <summary>
    /// How much nourishment a sabpole leaves just by being somewhere, per unit of its body area per
    /// second.
    /// </summary>
    /// <remarks>
    /// Tiny: a classic founder leaves about a fortieth of a unit a second.
    /// </remarks>
    public static float PresenceNourishmentPerArea { get; set; } = 0.0005f;

    /// <summary>
    /// How much nourishment a sabpole leaves where it dies, per unit of its body area.
    /// </summary>
    /// <remarks>
    /// A lot: a dead adult founder leaves fifty or so, enough to make the ground round it thoroughly
    /// fertile for a while, so a die-off seeds the regrowth that comes after it.
    /// </remarks>
    public static float DeathNourishmentPerArea { get; set; } = 1;

    /// <summary>
    /// How much nourishment a seedling uses up from the square it takes root in.
    /// </summary>
    public static float SeedlingNourishment { get; set; } = 1;

    /// <summary>
    /// How much more nourishment than <see cref="SeedlingNourishment"/> a square has to hold for a
    /// seedling to take root there, so that it has something to grow on.
    /// </summary>
    public static float SeedlingReserve { get; set; } = 0.5f;

    /// <summary>
    /// How much nourishment a plant uses up from the square under it, per unit of area it grows,
    /// while it's tiny.
    /// </summary>
    /// <remarks>
    /// Rising with size: see <see cref="GrowthCostDoublingArea"/>. A plant whose square can't pay for
    /// a step of growth stops growing for good, so how much nourishment there is sets how big plants
    /// get.
    /// </remarks>
    public static float GrowthNourishmentPerArea { get; set; } = 0.15f;

    /// <summary>
    /// How much area a plant has when growing costs twice what it costs a seedling, and three times
    /// at twice this, and so on: growing costs <see cref="GrowthNourishmentPerArea"/> times one plus
    /// the plant's area over this.
    /// </summary>
    public static float GrowthCostDoublingArea { get; set; } = 3;

    /// <summary>
    /// How long a plant takes to die once it stops growing, in seconds: it fades from fresh to
    /// nothing over this long, then goes.
    /// </summary>
    public static float PlantDyingTime { get; set; } = 30;

    /// <summary>
    /// How much nourishment a plant gives back to the square under it as it dies, per unit of its
    /// area, spread over its dying.
    /// </summary>
    public static float DyingNourishmentPerArea { get; set; } = 1;

    /// <summary>
    /// How near a plant has to be, centre to centre, to crowd the ground and make it less fertile.
    /// </summary>
    /// <remarks>
    /// What bounds how thickly plants grow on fertile ground: raise it for fewer, sparser plants.
    /// </remarks>
    public static float CrowdingReach { get; set; } = 4;

    /// <summary>
    /// How many plants within <see cref="CrowdingReach"/> make the ground not fertile at all. Fewer
    /// take fertility away as the square of what's left: one leaves 44% of it, two 11%.
    /// </summary>
    public static float FullyCrowdedNeighbours { get; set; } = 3;

    // Founding: the world starts empty, and is nourished in drops until thickets grow that can feed
    // the founders, who are spawned into them a batch at a time until there have been enough.

    /// <summary>
    /// How many sabpoles the world has to reach before it stops founding them and dropping
    /// nourishment, and is left to itself.
    /// </summary>
    public static int StartingPopulation { get; set; } = 30;

    /// <summary>
    /// How few sabpoles there have to be for drops of nourishment to start again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    public static int RenourishingPopulation { get; set; } = 15;

    /// <summary>
    /// How few sabpoles there have to be for founders to start being spawned again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    public static int RefoundingPopulation { get; set; } = 10;

    /// <summary>
    /// Whether drops of nourishment and founders fade out as the population grows, and back in as it shrinks,
    /// rather than stopping and starting at <see cref="StartingPopulation"/>,
    /// <see cref="RenourishingPopulation"/> and <see cref="RefoundingPopulation"/>.
    /// </summary>
    /// <remarks>
    /// They come at their full rate up to one population and not at all from another, and in between slow
    /// down evenly from the one to the other.
    /// </remarks>
    public static bool FoundingFades { get; set; }

    /// <summary>
    /// The most sabpoles there can be for founders to come at their full rate, if <see cref="FoundingFades"/>.
    /// </summary>
    public static int FullFoundingPopulation { get; set; } = 20;

    /// <summary>
    /// How many sabpoles there have to be for no founders to come at all, if <see cref="FoundingFades"/>.
    /// </summary>
    public static int NoFoundingPopulation { get; set; } = 80;

    /// <summary>
    /// The most sabpoles there can be for drops of nourishment to come at their full rate, if
    /// <see cref="FoundingFades"/>.
    /// </summary>
    public static int FullDroppingPopulation { get; set; } = 30;

    /// <summary>
    /// How many sabpoles there have to be for no nourishment to drop at all, if <see cref="FoundingFades"/>.
    /// </summary>
    public static int NoDroppingPopulation { get; set; } = 120;

    /// <summary>
    /// How many founders are spawned into a thicket at once.
    /// </summary>
    public static int FounderBatch { get; set; } = 5;

    /// <summary>
    /// How long, at least, between batches of founders, in seconds.
    /// </summary>
    public static float FounderBatchInterval { get; set; } = 15;

    /// <summary>
    /// How much fresh plant area there has to be within <see cref="ThicketReach"/> of somewhere for
    /// it to count as a thicket that can feed a batch of founders. A dying plant counts for its area
    /// times how fresh it still is.
    /// </summary>
    public static float ThicketArea { get; set; } = 60;

    /// <summary>
    /// Whether founders are spawned into the best thicket there is, rather than into any of them,
    /// picked at random.
    /// </summary>
    /// <remarks>
    /// The best stays the best for a while, so batches tend to land in the same place.
    /// </remarks>
    public static bool FoundersPickBestThicket { get; set; } = true;

    /// <summary>
    /// How far round somewhere counts towards whether it's a thicket.
    /// </summary>
    public static float ThicketReach { get; set; } = 15;

    /// <summary>
    /// How far founders are spawned from any sabpole already alive, at least, so they don't compete
    /// for food others are already eating.
    /// </summary>
    public static float FounderClearance { get; set; } = 50;

    // Currents: see Currents. There are none unless a world's rules say so.

    /// <summary>
    /// How fast the steady part of the current flows, the same everywhere, in world units per second.
    /// </summary>
    public static float CurrentSpeed { get; set; }

    /// <summary>
    /// Which way the steady part of the current flows, in degrees clockwise from the right of the
    /// screen: a bit north of west.
    /// </summary>
    public static float CurrentDirection { get; set; } = 202.5f;

    /// <summary>
    /// How fast the part of the current that varies from place to place and over time flows, on
    /// average, in world units per second.
    /// </summary>
    public static float CurrentVariation { get; set; }

    /// <summary>
    /// About how long the varying part of the current takes to change completely, in seconds.
    /// </summary>
    public static float CurrentPeriod { get; set; } = 120;

    /// <summary>
    /// The most mass, which is to say body area, that the current carries along at its full speed.
    /// Anything heavier drifts more slowly in inverse proportion.
    /// </summary>
    public static float CurrentMass { get; set; } = 3;

    // Each drop of nourishment is different: how long until the next, how much it leaves and how far it
    // reaches are each picked evenly between a least and a most. The same for both is no variety.

    /// <summary>
    /// The least time, in seconds, from one drop of nourishment landing somewhere at random to the
    /// next, while the world is dropping. The first lands at once.
    /// </summary>
    public static float NourishmentDropMinInterval { get; set; } = 12;

    /// <summary>
    /// The most time from one drop of nourishment to the next: see
    /// <see cref="NourishmentDropMinInterval"/>.
    /// </summary>
    public static float NourishmentDropMaxInterval { get; set; } = 12;

    /// <summary>
    /// The least nourishment a drop leaves in the square it's centred on. Squares round it get less,
    /// as a bell curve.
    /// </summary>
    public static float NourishmentDropMinPeak { get; set; } = 15;

    /// <summary>
    /// The most nourishment a drop leaves in the square it's centred on: see
    /// <see cref="NourishmentDropMinPeak"/>.
    /// </summary>
    public static float NourishmentDropMaxPeak { get; set; } = 15;

    /// <summary>
    /// The least far a drop of nourishment reaches: the standard deviation of its bell curve, in world
    /// units.
    /// </summary>
    public static float NourishmentDropMinSpread { get; set; } = 25;

    /// <summary>
    /// The furthest a drop of nourishment reaches: see <see cref="NourishmentDropMinSpread"/>.
    /// </summary>
    public static float NourishmentDropMaxSpread { get; set; } = 25;
}
