using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// One particular organ, of any type.
/// </summary>
/// <remarks>
/// Organs usually implement <see cref="IOrgan{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IOrganType"/>.
/// </remarks>
public interface IOrgan : IEntity<IOrgan, IOrganType>;

/// <summary>
/// One particular organ, and in its static members, what's true of every organ of its type.
/// </summary>
/// <remarks>
/// A type that needs more than the static members allow can have an <see cref="OrganType{TOrgan}"/> of its own: see
/// <see cref="OrganAttribute{TOrganType}"/>.
/// </remarks>
public interface IOrgan<TSelf> : IOrgan, IEntity<TSelf, IOrgan, IOrganType>
    where TSelf : class, IOrgan<TSelf>
{
    /// <summary>
    /// Makes a new organ of this type.
    /// </summary>
    static abstract TSelf Create();

    static IOrganType IEntity<TSelf, IOrgan, IOrganType>.CreateDefaultType() => new OrganType<TSelf>();
}
