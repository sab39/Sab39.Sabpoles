using System.Collections.Frozen;
using System.Collections.Immutable;

using Microsoft.Extensions.DependencyInjection;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Finds the types of organ there are.
/// </summary>
public static class OrganTypes
{
    /// <summary>
    /// Every type here that's marked with <see cref="OrganAttribute"/>, in order of identifier. Not the body's, since a body isn't part of anything.
    /// </summary>
    public static ImmutableArray<IOrganType> All { get; }
        = [.. new ServiceCollection().AddEntityTypes<IOrgan, IOrganType>().Select(service => (IOrganType)service.ImplementationInstance!)];

    private static readonly FrozenDictionary<string, IOrganType> byIdentifier = All.ToFrozenDictionary(type => type.Identifier);

    /// <summary>
    /// The type marked with <see cref="OrganAttribute"/> that has this identifier, or null if there isn't one.
    /// </summary>
    public static IOrganType? Find(string identifier) => byIdentifier.GetValueOrDefault(identifier);
}
