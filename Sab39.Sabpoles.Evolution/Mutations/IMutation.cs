using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// One particular mutation, of any type.
/// </summary>
/// <remarks>
/// Mutations usually implement <see cref="IMutation{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IMutationType"/>.
/// </remarks>
public interface IMutation : IEntity<IMutation, IMutationType>
{
    MutationId Id { get; }

    /// <summary>
    /// The organs this adds.
    /// </summary>
    IReadOnlyList<OrganAddition> Additions => [];

    /// <summary>
    /// The organs this removes.
    /// </summary>
    IReadOnlyList<OrganRemoval> Removals => [];
}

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
    /// Makes a new mutation of this type, or null if it can't happen to a sabpole like this.
    /// </summary>
    static abstract TSelf? Create(MutationContext context);

    static IMutationType IEntity<TSelf, IMutation, IMutationType>.CreateDefaultType() => new MutationType<TSelf>();
}
