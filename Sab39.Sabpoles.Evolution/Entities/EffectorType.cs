using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// The type of effector that <typeparamref name="TEffector"/> is, which goes by its static members.
/// </summary>
/// <remarks>
/// Not sealed, so that a type of effector can derive its own from this and override whatever it needs to. It says so
/// with <see cref="EffectorAttribute{TEffectorType}"/>.
/// </remarks>
public class EffectorType<TEffector> : EntityTypeBase<TEffector, IEffector, IEffectorType>, IEffectorType
    where TEffector : class, IEffector<TEffector>
{
    /// <summary>
    /// For <see cref="IEffector{TSelf}"/> and derived classes. Anything else wants the one that's already there.
    /// </summary>
    protected internal EffectorType() { }

    public virtual TEffector CreateEffector() => TEffector.Create();
    IEffector IEffectorType.CreateEffector() => CreateEffector();
}
