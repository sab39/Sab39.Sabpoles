using System.Collections.Immutable;
using System.Reflection;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Marks a property of an organ as something that changes during a sabpole's life and has to be saved with it. It has to be a <see cref="float"/>, or one that can be
/// null, with a setter, which can be private.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class StateAttribute : Attribute;

/// <summary>
/// One of the properties of a type of organ that's marked with <see cref="StateAttribute"/>.
/// </summary>
/// <param name="Name">The property's name.</param>
/// <param name="Get">What it is now for an organ of that type.</param>
/// <param name="Set">Puts it back to what it was.</param>
public sealed record OrganState(string Name, Func<IOrgan, float?> Get, Action<IOrgan, float?> Set)
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>
    /// Finds them all, in order of name.
    /// </summary>
    public static ImmutableArray<OrganState> FindAll(Type organ)
        => [
            .. from property in organ.GetProperties(AnyInstance)
               where property.IsDefined(typeof(StateAttribute))
               orderby property.Name
               select Create(organ, property),
        ];

    private static OrganState Create(Type organ, PropertyInfo property)
    {
        // A private setter is only there on the property of the class that declares it, not a derived one's.
        var declared = property.DeclaringType!.GetProperty(property.Name, AnyInstance)!;
        if (declared.SetMethod is null) throw new InvalidOperationException($"{organ}.{property.Name} is marked as state, so it has to have a setter.");
        if (declared.PropertyType != typeof(float) && declared.PropertyType != typeof(float?)) throw new InvalidOperationException($"{organ}.{property.Name} is marked as state, but isn't a number.");

        var isNullable = declared.PropertyType == typeof(float?);
        return new(
            property.Name,
            each => (float?)declared.GetValue(each),
            (each, value) => declared.SetValue(each, isNullable ? value : value ?? throw new InvalidDataException($"{each.Id} has to have a value for {property.Name}.")));
    }
}
