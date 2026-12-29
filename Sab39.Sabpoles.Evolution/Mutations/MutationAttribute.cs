using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Opts a class in to being one of the types of mutation there are, described by a plain <see cref="MutationType{TMutation}"/> of that class.
/// </summary>
/// <remarks>
/// Not sealed, so that looking for this finds <see cref="MutationAttribute{TMutationType}"/> too.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class MutationAttribute : EntityAttribute<IMutation, IMutationType>;

/// <summary>
/// Opts a class in to being one of the types of mutation there are, described by a <typeparamref name="TMutationType"/>.
/// </summary>
/// <remarks>
/// <typeparamref name="TMutationType"/> has to be a type for the class this is on, but nothing checks that it is.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MutationAttribute<TMutationType> : MutationAttribute
    where TMutationType : class, IMutationType, new()
{
    protected override TMutationType CreateCustomType() => new();
}
