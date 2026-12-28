using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// The type of receptor that <typeparamref name="TReceptor"/> is, which goes by its static members.
/// </summary>
/// <remarks>
/// Not sealed, so that a type of receptor can derive its own from this and override whatever it needs to. It says so
/// with <see cref="ReceptorAttribute{TReceptorType}"/>.
/// </remarks>
public class ReceptorType<TReceptor> : EntityTypeBase<TReceptor, IReceptor, IReceptorType>, IReceptorType
    where TReceptor : class, IReceptor<TReceptor>
{
    /// <summary>
    /// For <see cref="IReceptor{TSelf}"/> and derived classes. Anything else wants the one that's already there.
    /// </summary>
    protected internal ReceptorType() { }

    public virtual TReceptor CreateReceptor() => TReceptor.Create();
    IReceptor IReceptorType.CreateReceptor() => CreateReceptor();
}
