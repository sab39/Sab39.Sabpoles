using Sab39.Core.Entities;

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

    public virtual float DefaultLikelihood => TMutation.DefaultLikelihood;

    public virtual TMutation? CreateMutation(MutationContext context) => TMutation.Create(context);
    IMutation? IMutationType.CreateMutation(MutationContext context) => CreateMutation(context);
}
