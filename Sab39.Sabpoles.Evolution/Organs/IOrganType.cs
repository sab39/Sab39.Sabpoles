using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A type of organ, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IOrganType : IEntityType<IOrgan, IOrganType>
{
    /// <summary>
    /// Makes a new organ of this type, to be part of <paramref name="parent"/>. It isn't one of its parent's children until it's added.
    /// </summary>
    IOrgan CreateOrgan(OrganId id, IOrgan? parent);
}
