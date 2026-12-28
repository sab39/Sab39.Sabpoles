using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// Opts a class in to being one of the types of effector there are, described by a plain <see cref="EffectorType{TEffector}"/> of that class.
/// </summary>
/// <remarks>
/// Not sealed, so that looking for this finds <see cref="EffectorAttribute{TEffectorType}"/> too.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class EffectorAttribute : EntityAttribute<IEffector, IEffectorType>;

/// <summary>
/// Opts a class in to being one of the types of effector there are, described by a <typeparamref name="TEffectorType"/>.
/// </summary>
/// <remarks>
/// <typeparamref name="TEffectorType"/> has to be a type for the class this is on, but nothing checks that it is.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class EffectorAttribute<TEffectorType> : EffectorAttribute
    where TEffectorType : class, IEffectorType, new()
{
    protected override TEffectorType CreateCustomType() => new();
}
