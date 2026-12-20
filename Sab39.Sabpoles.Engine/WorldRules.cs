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
    /// How fast the starting brain swims, in world units per second. Founders and newborns start
    /// out moving at this speed too.
    /// </summary>
    public const float StartingSwimSpeed = 15;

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
    /// How hard a full turn spins a sabpole, in radians per second squared.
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
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    public const float EnergyPerArea = 1;

    /// <summary>
    /// How much energy staying alive costs, per unit of body area per second, before swimming.
    /// </summary>
    /// <remarks>
    /// Together with swimming at the starting thrust, one sixtieth of capacity, so a full sabpole
    /// with the starting brain that never eats lasts a minute.
    /// </remarks>
    public const float MetabolismPerArea = EnergyPerArea / 120;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    public const float SwimCostPerArea = EnergyPerArea / 60;

    /// <summary>
    /// The energy level, as a fraction of capacity, that a sabpole with no willingness to eat waits
    /// to fall to before it eats.
    /// </summary>
    public const float LeastHunger = 0.2f;

    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    public const float GrowthCostPerArea = 0.5f;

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
    public const float MatingCostFraction = 0.1f;

    /// <summary>
    /// The genetic distance, from 0 to 1, at which a pairing is certain to be infertile. Closer
    /// than that, the chance of infertility rises linearly with distance.
    /// </summary>
    public const float InfertileDistance = 0.5f;

    /// <summary>
    /// The radius a fetus starts at when it is conceived.
    /// </summary>
    public const float ConceptionRadius = 0.5f;

    /// <summary>
    /// The energy a pregnancy has cost the mother when, at average willingness to give birth, she
    /// gives birth.
    /// </summary>
    public const float AveragePregnancyCost = 8;

    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over.
    /// </summary>
    public const float BirthCostPerArea = 0.5f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity. The mother provides it.
    /// </summary>
    public const float NewbornEnergyFraction = 0.5f;

    public const float PlantRadius = 1;

    public const float PlantEnergy = 10;

    /// <summary>
    /// How many plants there can be at once. New ones stop appearing when there are this many.
    /// </summary>
    public const int MaxPlants = 80;

    /// <summary>
    /// How many new plants appear per second, while there's room for them.
    /// </summary>
    public const float PlantsPerSecond = 3;
}
