using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// Opts a class in to being one of the types of receptor there are, described by a plain <see cref="ReceptorType{TReceptor}"/> of that class.
/// </summary>
/// <remarks>
/// Not sealed, so that looking for this finds <see cref="ReceptorAttribute{TReceptorType}"/> too.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class ReceptorAttribute : EntityAttribute<IReceptor, IReceptorType>;

/// <summary>
/// Opts a class in to being one of the types of receptor there are, described by a <typeparamref name="TReceptorType"/>.
/// </summary>
/// <remarks>
/// <typeparamref name="TReceptorType"/> has to be a type for the class this is on, but nothing checks that it is.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ReceptorAttribute<TReceptorType> : ReceptorAttribute
    where TReceptorType : class, IReceptorType, new()
{
    protected override TReceptorType CreateCustomType() => new();
}
