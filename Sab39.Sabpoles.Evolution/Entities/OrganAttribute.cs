using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// Opts a class in to being one of the types of organ there are, described by a plain <see cref="OrganType{TOrgan}"/> of that class.
/// </summary>
/// <remarks>
/// Not sealed, so that looking for this finds <see cref="OrganAttribute{TOrganType}"/> too.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class OrganAttribute : EntityAttribute<IOrgan, IOrganType>;

/// <summary>
/// Opts a class in to being one of the types of organ there are, described by a <typeparamref name="TOrganType"/>.
/// </summary>
/// <remarks>
/// <typeparamref name="TOrganType"/> has to be a type for the class this is on, but nothing checks that it is.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OrganAttribute<TOrganType> : OrganAttribute
    where TOrganType : class, IOrganType, new()
{
    protected override TOrganType CreateCustomType() => new();
}
