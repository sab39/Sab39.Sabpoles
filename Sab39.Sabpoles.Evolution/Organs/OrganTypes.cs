using System.Collections.Frozen;

using Microsoft.Extensions.DependencyInjection;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Finds the types of organ there are.
/// </summary>
public static class OrganTypes
{
    private static readonly FrozenDictionary<string, IOrganType> byIdentifier = new ServiceCollection()
        .AddEntityTypes<IOrgan, IOrganType>()
        .Select(service => (IOrganType)service.ImplementationInstance!)
        .ToFrozenDictionary(type => type.Identifier);

    /// <summary>
    /// The type marked with <see cref="OrganAttribute"/> that has this identifier, or null if there isn't one.
    /// </summary>
    public static IOrganType? Find(string identifier) => byIdentifier.GetValueOrDefault(identifier);
}
