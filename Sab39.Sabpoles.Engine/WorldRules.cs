namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The rules of the world: the numbers to tweak to see what it does.
/// </summary>
/// <remarks>
/// Energy is measured so that a full sabpole holds one unit per unit of body area. Everything that
/// costs energy is in those units, so most of what is here reads as a fraction of a sabpole.
/// </remarks>
public static class WorldRules
{
    /// <summary>
    /// How many sabpoles the world starts with.
    /// </summary>
    public const int StartingPopulation = 30;

    /// <summary>
    /// How fast the starting brain swims with the founders' muscles, in world units per second.
    /// Founders and newborns start out moving at this speed too.
    /// </summary>
    /// <remarks>
    /// Slow, so that a sabpole tends to stay in one area, which gives populations in different
    /// places the chance to drift apart.
    /// </remarks>
    public const float StartingSwimSpeed = 5;

    /// <summary>
    /// The founders' <see cref="Genes.MuscleStrength"/>: weak, for the same reason as
    /// <see cref="StartingSwimSpeed"/>. Fins are drawn relative to this.
    /// </summary>
    public const float FounderMuscleStrength = 0.3f;

    /// <summary>
    /// The founders' <see cref="Genes.TailLength"/>: long. Tails are drawn relative to this.
    /// </summary>
    public const float FounderTailLength = 2;

    /// <summary>
    /// How strongly the water slows moving and turning, as the fraction of speed lost per second.
    /// </summary>
    /// <remarks>
    /// A sabpole's top speed is its thrust's acceleration divided by this.
    /// </remarks>
    public const float WaterDrag = 1;

    /// <summary>
    /// How hard full thrust accelerates a sabpole forward, in world units per second squared,
    /// whatever its size.
    /// </summary>
    public const float MaxSwimAcceleration = 30;

    /// <summary>
    /// How hard a full turn spins a sabpole, in radians per second squared, per unit of
    /// <see cref="Genes.TailLength"/>.
    /// </summary>
    public const float MaxTurnAcceleration = 10;

    /// <summary>
    /// How strongly the water slows turning, as the fraction of turning speed lost per second.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="WaterDrag"/>, and high enough that the tail swinging a sabpole
    /// round settles with only a slight overshoot rather than wagging back and forth.
    /// </remarks>
    public const float TurnDrag = 5;

    /// <summary>
    /// How strongly the tail's drag turns a sabpole to face the way it is moving, in radians per
    /// second squared per unit of sideways speed, per unit of <see cref="Genes.TailLength"/>.
    /// </summary>
    /// <remarks>
    /// Sideways speed being speed times the sine of the angle between facing and moving, so a
    /// sabpole knocked side-on at full speed swings round hard, and one barely drifting barely
    /// turns.
    /// </remarks>
    public const float TailStabilityPerLength = 0.5f;

    /// <summary>
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    public const float EnergyPerArea = 1;

    /// <summary>
    /// How much energy staying alive costs, per unit of body area per second, before swimming.
    /// </summary>
    /// <remarks>
    /// Together with swimming at the starting thrust, one hundred and twentieth of capacity, so a
    /// full sabpole with the starting brain that never eats lasts two minutes, before its tail,
    /// eating and learning add to that.
    /// </remarks>
    public const float MetabolismPerArea = EnergyPerArea / 240;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    public const float SwimCostPerArea = EnergyPerArea / 120;

    /// <summary>
    /// How much energy turning at full turn costs, per unit of body area per second, per unit of
    /// <see cref="Genes.TailLength"/>. Less turn costs proportionally less.
    /// </summary>
    public const float TurnCostPerArea = SwimCostPerArea / 2;

    /// <summary>
    /// How much having a tail adds to the cost of staying alive, per unit of body area per second,
    /// per unit of <see cref="Genes.TailLength"/>: it's more body to keep.
    /// </summary>
    public const float TailUpkeepPerArea = MetabolismPerArea * 0.2f;

    /// <summary>
    /// How much being able to eat adds to the cost of staying alive, per unit of body area per
    /// second, per unit of <see cref="Genes.EatingEfficiency"/>.
    /// </summary>
    /// <remarks>
    /// Marginal: a founder pays an extra twentieth of metabolism for it.
    /// </remarks>
    public const float EatingUpkeepPerArea = MetabolismPerArea * 0.00625f;

    /// <summary>
    /// What being ready to eat with nothing to eat costs, per unit of body area per second, per
    /// unit of <see cref="Genes.EatingEfficiency"/>, at full willingness to eat. Less willingness
    /// costs proportionally less, and touching any plant costs nothing.
    /// </summary>
    /// <remarks>
    /// Tiny: a founder at average willingness pays an extra fiftieth of metabolism away from food.
    /// </remarks>
    public const float IdleAppetiteCostPerArea = MetabolismPerArea * 0.005f;

    /// <summary>
    /// The energy level, as a fraction of capacity, that a sabpole with no willingness to eat waits
    /// to fall to before it eats.
    /// </summary>
    public const float LeastHunger = 0.2f;

    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    public const float GrowthCostPerArea = 0.25f;

    /// <summary>
    /// The sum of willingness and energy, each as a fraction from 0 to 1, that a sabpole has to
    /// exceed to try mating in a role.
    /// </summary>
    /// <remarks>
    /// So with willingness at an average 0.5, it takes more than 60% energy.
    /// </remarks>
    public const float MatingThreshold = 1.1f;

    /// <summary>
    /// What trying to mate costs, as a fraction of the sabpole's own capacity, whether or not
    /// anything comes of it.
    /// </summary>
    public const float MatingCostFraction = 0.05f;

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
    public const float InfertilityPerDistance = 10;

    /// <summary>
    /// How much each trait's dimorphism varies from child to child: the standard deviation of the
    /// noise added to it each time a trait is inherited.
    /// </summary>
    public const float DimorphismSpread = 0.2f;

    /// <summary>
    /// The radius a fetus starts at when it is conceived.
    /// </summary>
    public const float ConceptionRadius = 0.5f;

    /// <summary>
    /// The energy a pregnancy has cost the mother when, at average willingness to give birth, she
    /// gives birth.
    /// </summary>
    /// <remarks>
    /// Moves with <see cref="GrowthCostPerArea"/>, which is what a pregnancy costs, so that changing
    /// what growth costs doesn't change how long pregnancies last.
    /// </remarks>
    public const float AveragePregnancyCost = 4;

    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over.
    /// </summary>
    public const float BirthCostPerArea = 0.25f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity. The mother provides it.
    /// </summary>
    public const float NewbornEnergyFraction = 0.5f;

    /// <summary>
    /// How much energy a plant holds per unit of its area.
    /// </summary>
    /// <remarks>
    /// So a plant of radius 1 holds 10, as the fixed-size plants before growing ones did.
    /// </remarks>
    public const float PlantEnergyPerArea = 10 / float.Pi;

    /// <summary>
    /// How much area a plant gains per second while it isn't touching another plant.
    /// </summary>
    /// <remarks>
    /// Constant in area, so radius grows as the square root of time.
    /// </remarks>
    public const float PlantGrowthPerSecond = 0.15f;

    /// <summary>
    /// How big a newly spawned plant is.
    /// </summary>
    public const float SeedlingRadius = 0.3f;

    /// <summary>
    /// How many times a second a plant tries to spawn. Each try is at a random place, and fails if
    /// a plant is already there, so the more of the world is plant the fewer succeed.
    /// </summary>
    public const float PlantSpawnAttemptsPerSecond = 6;

    /// <summary>
    /// How many tries at spawning a plant the world starts with.
    /// </summary>
    public const int StartingPlantAttempts = 120;

    /// <summary>
    /// The largest a starting plant can be, if it has room. Each is somewhere between a seedling
    /// and this, evenly in radius.
    /// </summary>
    /// <remarks>
    /// Set so that 60 starting plants would come to about the same area in all, about 126, as the
    /// 40 fixed plants of radius 1 the world used to start with. There are twice that many now.
    /// </remarks>
    public const float StartingPlantMaxRadius = 1.25f;
}
