using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// One particular receptor, of any type.
/// </summary>
/// <remarks>
/// Receptors usually implement <see cref="IReceptor{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IReceptorType"/>.
/// </remarks>
public interface IReceptor : IEntity<IReceptor, IReceptorType>;

/// <summary>
/// One particular receptor, and in its static members, what's true of every receptor of its type.
/// </summary>
/// <remarks>
/// A type that needs more than the static members allow can have a <see cref="ReceptorType{TReceptor}"/> of its own: see
/// <see cref="ReceptorAttribute{TReceptorType}"/>.
/// </remarks>
public interface IReceptor<TSelf> : IReceptor, IEntity<TSelf, IReceptor, IReceptorType>
    where TSelf : class, IReceptor<TSelf>
{
    /// <summary>
    /// Makes a new receptor of this type.
    /// </summary>
    static abstract TSelf Create();

    static IReceptorType IEntity<TSelf, IReceptor, IReceptorType>.CreateDefaultType() => new ReceptorType<TSelf>();
}
