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
    /// How fast every sabpole swims, in world units per second.
    /// </summary>
    public const float SwimSpeed = 15;

    /// <summary>
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    public const float EnergyPerArea = 1;

    /// <summary>
    /// How much energy staying alive costs, per unit of body area per second.
    /// </summary>
    /// <remarks>
    /// One sixtieth of capacity, so a full sabpole that never eats lasts a minute.
    /// </remarks>
    public const float MetabolismPerArea = EnergyPerArea / 60;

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
