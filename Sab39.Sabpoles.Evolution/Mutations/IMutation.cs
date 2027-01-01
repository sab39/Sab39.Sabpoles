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
    /// How much this counts towards how genetically different two sabpoles are if only one of them has it, compared with an ordinary mutation: see
    /// <see cref="GeneticDistance"/>. It's settled when the mutation happens, and never changes.
    /// </summary>
    float Distance => 1;

    /// <summary>
    /// How much this counts for in one sabpole in particular, which has it: <see cref="Distance"/>, unless it goes by what else there is to the sabpole.
    /// </summary>
    /// <remarks>
    /// If this is 0, that sabpole is no different for having it. Two that both have it differ by however much more it counts for in one than in the other.
    /// It can only go by what never changes once the sabpole's born, since how different two are is only worked out once.
    /// </remarks>
    float GetDistanceIn(Phenotype sabpole) => Distance;

    /// <summary>
    /// Where this comes in the order mutations are applied in: after every other mutation that the sabpole it first happened to had already.
    /// </summary>
    /// <remarks>
    /// So it's applied to much the same body as it happened to, and one that undoes another always comes after it. Mutations that happened
    /// separately can have the same number.
    /// </remarks>
    int Sequence { get; }

    /// <summary>
    /// The ID of the organ this applies to. In a sabpole that doesn't have it, this is dormant, and does nothing.
    /// </summary>
    OrganId OrganId { get; }

    /// <summary>
    /// Does whatever this does to a body that's being made.
    /// </summary>
    /// <param name="organ">The organ with <see cref="OrganId"/>.</param>
    /// <param name="builder">What to change the body with.</param>
    void ApplyTo(IOrgan organ, BodyBuilder builder);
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
    /// The chance, from 0 to 1, of this type of mutation happening to any one organ it applies to in a new child, unless a world says otherwise.
    /// </summary>
    static abstract float Likelihood { get; }

    /// <inheritdoc cref="IMutationType.DistanceWeight"/>
    static virtual float DistanceWeight => 1;

    /// <inheritdoc cref="IMutationType.HappensToUseless"/>
    static virtual bool HappensToUseless => false;

    /// <summary>
    /// What to multiply <see cref="Likelihood"/> by for one organ in particular.
    /// </summary>
    static virtual float GetLikelihoodFactor(MutationContext context) => 1;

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
