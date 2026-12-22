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
    /// How fast the starting brain swims with the founders' muscles, in world units per second.
    /// Founders and newborns start out moving at this speed too.
    /// </summary>
    /// <remarks>
    /// Slow, so that a sabpole tends to stay in one area, which gives populations in different
    /// places the chance to drift apart.
    /// </remarks>
    public static float StartingSwimSpeed { get; set; } = 5;

    /// <summary>
    /// The founders' <see cref="Genes.Hue"/>: violet, about as far round the colour wheel from the
    /// plants as can be, so that eyes tuned to plants barely see them.
    /// </summary>
    public static float FounderHue { get; set; } = 270;

    /// <summary>
    /// The hue plants are, in degrees round the colour wheel: the green they are drawn in, and what
    /// eyes are tuned to.
    /// </summary>
    public static float PlantHue { get; set; } = 101;

    /// <summary>
    /// The founders' <see cref="Genes.MuscleStrength"/>: weak, for the same reason as
    /// <see cref="StartingSwimSpeed"/>. Fins are drawn relative to this.
    /// </summary>
    public static float FounderMuscleStrength { get; set; } = 0.3f;

    /// <summary>
    /// The founders' <see cref="Genes.TailLength"/>: long. Tails are drawn relative to this.
    /// </summary>
    public static float FounderTailLength { get; set; } = 2;

    /// <summary>
    /// The founders' eyes' <see cref="EyeGenes.FieldOfView"/>, in degrees. Eyes are drawn bulging
    /// out of the skin relative to this.
    /// </summary>
    public static float FounderEyeFieldOfView { get; set; } = 90;

    /// <summary>
    /// How far the founders' eyes are turned off straight ahead, each to its own side, in degrees:
    /// their <see cref="EyeGenes.Direction"/>.
    /// </summary>
    /// <remarks>
    /// A third of the field of view, so the two fields overlap by a third of each and together
    /// see 150° round the front.
    /// </remarks>
    public static float FounderEyeTurn => FounderEyeFieldOfView / 3;

    /// <summary>
    /// The founders' eyes' <see cref="EyeGenes.Range"/>, in world units. Eyeballs are drawn sized
    /// relative to this.
    /// </summary>
    public static float FounderSightRange { get; set; } = 40;

    /// <summary>
    /// The founders' eyes' <see cref="EyeGenes.ConeHueWidth"/>, in degrees.
    /// </summary>
    public static float FounderConeHueWidth { get; set; } = 40;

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

    /// <summary>
    /// How much energy staying alive costs, per unit of body area per second, before swimming.
    /// </summary>
    /// <remarks>
    /// Together with swimming at the starting thrust, one hundred and twentieth of capacity, so a
    /// full sabpole with the starting brain that never eats lasts two minutes, before its tail,
    /// eating and learning add to that.
    /// </remarks>
    public static float MetabolismPerArea { get; set; } = EnergyPerArea / 240;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    public static float SwimCostPerArea { get; set; } = EnergyPerArea / 120;

    /// <summary>
    /// How much energy turning costs, per unit of body area per second, when pushing at
    /// <see cref="MaxTurnAcceleration"/>. Pushing less hard costs proportionally less, so turning
    /// steadily costs only what holding the turn against the water takes.
    /// </summary>
    public static float TurnCostPerArea => SwimCostPerArea / 8;

    /// <summary>
    /// How much having a tail adds to the cost of staying alive, per unit of body area per second,
    /// per unit of <see cref="Genes.TailLength"/>: it's more body to keep.
    /// </summary>
    public static float TailUpkeepPerArea => MetabolismPerArea * 0.2f;

    /// <summary>
    /// How much being able to eat adds to the cost of staying alive, per unit of body area per
    /// second, per unit of <see cref="Genes.EatingEfficiency"/>.
    /// </summary>
    /// <remarks>
    /// Marginal: a founder pays an extra twentieth of metabolism for it.
    /// </remarks>
    public static float EatingUpkeepPerArea => MetabolismPerArea * 0.00625f;

    /// <summary>
    /// What being ready to eat with nothing to eat costs, per unit of body area per second, per
    /// unit of <see cref="Genes.EatingEfficiency"/>, at full willingness to eat. Less willingness
    /// costs proportionally less, and touching any plant costs nothing.
    /// </summary>
    /// <remarks>
    /// Tiny: a founder at average willingness pays an extra fiftieth of metabolism away from food.
    /// </remarks>
    public static float IdleAppetiteCostPerArea => MetabolismPerArea * 0.005f;


    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    public static float GrowthCostPerArea { get; set; } = 0.25f;

    /// <summary>
    /// The sum of willingness and energy, each as a fraction from 0 to 1, that a sabpole has to
    /// exceed to try mating in a role.
    /// </summary>
    /// <remarks>
    /// So with willingness at an average 0.5, it takes more than 80% energy.
    /// </remarks>
    public static float MatingThreshold { get; set; } = 1.3f;

    /// <summary>
    /// What trying to mate costs, as a fraction of the sabpole's own capacity, whether or not
    /// anything comes of it.
    /// </summary>
    public static float MatingCostFraction { get; set; } = 0.05f;

    /// <summary>
    /// The chance of a pairing being infertile, per unit of genetic distance from 0 to 1.
    /// </summary>
    /// <remarks>
    /// Purely probabilistic: the scalar genes never make a pairing certain to be infertile short of
    /// being as far apart as they can be. A hard cutoff is only for structural brain differences.
    /// </remarks>
    /// <remarks>
    /// Calibrated with the probe: in a well-mixed population, pairwise distance settles around 0.045
    /// and tops out near 0.06, so this makes an average pairing somewhat under half likely to be
    /// infertile and the most distant pairs more likely than not.
    /// </remarks>
    public static float InfertilityPerDistance { get; set; } = 9;

    /// <summary>
    /// How much each trait's dimorphism varies from child to child: the standard deviation of the
    /// noise added to it each time a trait is inherited.
    /// </summary>
    public static float DimorphismSpread { get; set; } = 0.2f;

    /// <summary>
    /// The radius a fetus starts at when it is conceived.
    /// </summary>
    public static float ConceptionRadius { get; set; } = 0.5f;

    /// <summary>
    /// The energy a pregnancy has cost the mother when, at average willingness to give birth, she
    /// gives birth.
    /// </summary>
    /// <remarks>
    /// Moves with <see cref="GrowthCostPerArea"/>, which is what a pregnancy costs, so that changing
    /// what growth costs doesn't change how long pregnancies last.
    /// </remarks>
    public static float AveragePregnancyCost { get; set; } = 4;

    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over.
    /// </summary>
    public static float BirthCostPerArea { get; set; } = 0.36f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity. The mother provides it.
    /// </summary>
    public static float NewbornEnergyFraction { get; set; } = 1;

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
    /// How much nourishment a sabpole leaves just by being somewhere, per unit of its body area per
    /// second.
    /// </summary>
    /// <remarks>
    /// Tiny: a founder leaves about a fortieth of a unit a second, against the sixth or so it leaves
    /// by eating.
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
    /// How many founders are spawned into a thicket at once.
    /// </summary>
    public static int FounderBatch { get; set; } = 5;

    /// <summary>
    /// How big founders are when they're spawned: babies.
    /// </summary>
    public static float FounderRadius { get; set; } = 2;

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
    /// How far round somewhere counts towards whether it's a thicket.
    /// </summary>
    public static float ThicketReach { get; set; } = 15;

    /// <summary>
    /// How far founders are spawned from any sabpole already alive, at least, so they don't compete
    /// for food others are already eating.
    /// </summary>
    public static float FounderClearance { get; set; } = 50;

    /// <summary>
    /// How often, in seconds, a drop of nourishment lands somewhere at random while the world is
    /// dropping. The first lands at once.
    /// </summary>
    public static float NourishmentDropInterval { get; set; } = 12;

    /// <summary>
    /// How much nourishment a drop leaves in the square it's centred on. Squares round it get less,
    /// as a bell curve <see cref="NourishmentDropSpread"/> wide.
    /// </summary>
    public static float NourishmentDropPeak { get; set; } = 15;

    /// <summary>
    /// How far a drop of nourishment reaches: the standard deviation of its bell curve, in world
    /// units.
    /// </summary>
    public static float NourishmentDropSpread { get; set; } = 25;
}
