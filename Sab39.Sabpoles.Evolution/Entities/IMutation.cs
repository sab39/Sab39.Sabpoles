using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// One particular mutation, of any type.
/// </summary>
/// <remarks>
/// Mutations usually implement <see cref="IMutation{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IMutationType"/>.
/// </remarks>
public interface IMutation : IEntity<IMutation, IMutationType>;

/// <summary>
/// One particular mutation, and in its static members, what's true of every mutation of its type.
/// </summary>
/// <remarks>
/// A type that needs more than the static members allow can have a <see cref="MutationType{TMutation}"/> of its own: see
/// <see cref="MutationAttribute{TMutationType}"/>.
/// </remarks>
public interface IMutation<TSelf> : IMutation, IEntity<TSelf, IMutation, IMutationType>
    where TSelf : class, IMutation<TSelf>
{
    /// <inheritdoc cref="IMutationType.DefaultLikelihood"/>
    static virtual float DefaultLikelihood => 1;

    /// <summary>
    /// Makes a new mutation of this type.
    /// </summary>
    static abstract TSelf Create();

    static IMutationType IEntity<TSelf, IMutation, IMutationType>.CreateDefaultType() => new MutationType<TSelf>();
}
