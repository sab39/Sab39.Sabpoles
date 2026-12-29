using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Genes;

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
}
