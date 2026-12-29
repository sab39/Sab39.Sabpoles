using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// One particular mutation, of any type.
/// </summary>
/// <remarks>
/// Mutations usually derive from <see cref="MutationBase{TOrgan}"/> and implement <see cref="IMutation{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IMutationType"/>.
/// </remarks>
public interface IMutation : IEntity<IMutation, IMutationType>
{
    MutationId Id { get; }

    /// <summary>
    /// How much this changes the hue of every sabpole that has it, in degrees either way.
    /// </summary>
    float HueShift => 0;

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
    /// <summary>
    /// The chance, from 0 to 1, of this type of mutation happening to any one organ it applies to in a new child.
    /// </summary>
    static abstract float Likelihood { get; }

    /// <summary>
    /// Whether this type of mutation is for organs like <paramref name="organ"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="MutationBase{TOrgan}"/> has this already.
    /// </remarks>
    static abstract bool AppliesTo(IOrgan organ);

    /// <summary>
    /// Makes a new mutation of this type, once it's been decided that it should happen, or null if it can't after all.
    /// </summary>
    static abstract TSelf? Create(MutationContext context);

    static IMutationType IEntity<TSelf, IMutation, IMutationType>.CreateDefaultType() => new MutationType<TSelf>();
}
