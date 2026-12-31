using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A type of organ, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IOrganType : IEntityType<IOrgan, IOrganType>
{
    /// <summary>
    /// The genes that every organ of this type has, always in the same order.
    /// </summary>
    IReadOnlyList<GeneType> Genes { get; }

    /// <summary>
    /// Makes a new organ of this type, to be part of <paramref name="parent"/>. It isn't one of its parent's children until it's added.
    /// </summary>
    /// <param name="id">The organ's ID.</param>
    /// <param name="parent">The organ it's part of, or null for the <see cref="SabpoleBody"/>.</param>
    /// <param name="genes">A value for each of its <see cref="Genes"/>, and maybe for other organs' too.</param>
    IOrgan CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes);

    /// <summary>
    /// Sets every gene of an organ of this type again. Only for before the sabpole it's part of is born.
    /// </summary>
    void SetGenes(IOrgan organ, IReadOnlyDictionary<GeneId, Gene> genes);

    /// <summary>
    /// The standard deviation of how much one of its genes changes in each child in this world, before <see cref="SabpoleBody.Mutability"/>.
    /// </summary>
    float GetDriftSize(World world, GeneType gene) => gene.DriftSize;

    /// <summary>
    /// Whether a gene with this value is inherited exactly as it is, without drifting.
    /// </summary>
    bool IsDriftless(GeneType type, Gene gene) => false;

    /// <summary>
    /// What there is about organs of this type that changes during a sabpole's life and has to be saved.
    /// </summary>
    IReadOnlyList<OrganState> State => [];

    /// <summary>
    /// The ID of the one that every body has from the start, without any mutation adding it, or null if they don't.
    /// </summary>
    OrganId? BuiltInId => null;

    /// <summary>
    /// What there is about organs of this type to watch over a whole population.
    /// </summary>
    IReadOnlyList<OrganMeasure> Measures => [];

    // What they cost, for all that a sabpole has together.

    /// <summary>
    /// Whether they might cost anything at all, in any of the ways here. If not, nothing has to ask.
    /// </summary>
    bool HasCosts => true;

    /// <summary>
    /// What organs of this type are counted as for what they cost, which can be the same for several types. Then any one of those types is asked for
    /// all of them, so they have to agree.
    /// </summary>
    Type CostGroup => GetType();

    /// <summary>
    /// What having them counts as spending energy on.
    /// </summary>
    EnergyUse UpkeepUse => EnergyUse.Upkeep;

    /// <summary>
    /// What they cost to have. An unborn child's mother pays it for the child.
    /// </summary>
    OrganUpkeep GetUpkeep(OrganCostContext context) => default;

    /// <summary>
    /// What using them counts as spending energy on.
    /// </summary>
    EnergyUse ExertionUse => EnergyUse.Upkeep;

    /// <summary>
    /// What it's cost to use them since the last time this was asked, for each unit of body area, and starts again from nothing. Being willing to mate makes this
    /// a little dearer. Only for one that's been born.
    /// </summary>
    /// <remarks>
    /// It's only asked several times a second, so how much they're used has to be added up every tick as it happens, and kept as state: see
    /// <see cref="StateAttribute"/>. Going by how they're being used at the time would make anything they did in between free.
    /// </remarks>
    float TakeExertion(OrganCostContext context) => 0;

    /// <summary>
    /// What it would cost to use them as hard as can be. Only for what carrying a child costs its mother.
    /// </summary>
    float GetFullExertion(OrganCostContext context) => 0;

    /// <summary>
    /// How many parts they count as, which makes a pregnancy longer and giving birth dearer.
    /// </summary>
    float GetComplexity(OrganCostContext context) => 0;

    /// <summary>
    /// How much heavier for its size they make a sabpole, as a fraction of what it usually is.
    /// </summary>
    float GetExtraWeight(OrganCostContext context) => 0;
}
