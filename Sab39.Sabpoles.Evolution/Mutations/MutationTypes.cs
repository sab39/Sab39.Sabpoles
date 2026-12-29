using System.Collections.Immutable;

using Microsoft.Extensions.DependencyInjection;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Finds the types of mutation there are.
/// </summary>
public static class MutationTypes
{
    /// <summary>
    /// Every type here that's marked with <see cref="MutationAttribute"/>, in order of identifier.
    /// </summary>
    public static ImmutableArray<IMutationType> All { get; }
        = [.. new ServiceCollection().AddEntityTypes<IMutation, IMutationType>().Select(service => (IMutationType)service.ImplementationInstance!)];
}
