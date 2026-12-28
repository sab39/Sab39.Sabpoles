using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// One particular effector, of any type.
/// </summary>
/// <remarks>
/// Effectors usually implement <see cref="IEffector{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IEffectorType"/>.
/// </remarks>
public interface IEffector : IEntity<IEffector, IEffectorType>;

/// <summary>
/// One particular effector, and in its static members, what's true of every effector of its type.
/// </summary>
/// <remarks>
/// A type that needs more than the static members allow can have an <see cref="EffectorType{TEffector}"/> of its own: see
/// <see cref="EffectorAttribute{TEffectorType}"/>.
/// </remarks>
public interface IEffector<TSelf> : IEffector, IEntity<TSelf, IEffector, IEffectorType>
    where TSelf : class, IEffector<TSelf>
{
    /// <summary>
    /// Makes a new effector of this type.
    /// </summary>
    static abstract TSelf Create();

    static IEffectorType IEntity<TSelf, IEffector, IEffectorType>.CreateDefaultType() => new EffectorType<TSelf>();
}
