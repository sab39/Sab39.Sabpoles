using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// The type of mutation that <typeparamref name="TMutation"/> is, which goes by its static members.
/// </summary>
/// <remarks>
/// Not sealed, so that a type of mutation can derive its own from this and override whatever it needs to. It says so
/// with <see cref="MutationAttribute{TMutationType}"/>.
/// </remarks>
public class MutationType<TMutation> : EntityTypeBase<TMutation, IMutation, IMutationType>, IMutationType
    where TMutation : class, IMutation<TMutation>
{
    /// <summary>
    /// For <see cref="IMutation{TSelf}"/> and derived classes. Anything else wants the one that's already there.
    /// </summary>
    protected internal MutationType() { }

    public Type MutationClass => typeof(TMutation);

    /// <inheritdoc cref="IMutationType.Likelihood"/>
    public virtual float Likelihood => TMutation.Likelihood;

    public virtual float DistanceWeight => TMutation.DistanceWeight;

    public virtual bool HappensToUseless => TMutation.HappensToUseless;

    /// <summary>
    /// The chance of this type of mutation happening to one organ in particular, which is less the lower <see cref="SabpoleBody.Mutability"/> is.
    /// </summary>
    public virtual float GetLikelihood(MutationContext context) => context.World.Get<MutationSettings>().GetChance(this) * TMutation.GetLikelihoodFactor(context) * context.Sabpole.Body.Mutability.Value;

    /// <summary>
    /// Whether this type of mutation is for organs like <paramref name="organ"/>.
    /// </summary>
    public virtual bool AppliesTo(IOrgan organ) => TMutation.AppliesTo(organ);

    /// <summary>
    /// Makes a new mutation of this type, once it's been decided that it should happen, or null if it can't after all.
    /// </summary>
    public virtual TMutation? Create(MutationContext context) => TMutation.Create(context);

    /// <inheritdoc cref="IMutationType.GetMutationFor"/>
    public virtual TMutation? GetMutationFor(MutationContext context)
        => AppliesTo(context.Organ) && context.Random.NextSingle() < GetLikelihood(context) ? Create(context) : null;

    IMutation? IMutationType.GetMutationFor(MutationContext context) => GetMutationFor(context);
}
