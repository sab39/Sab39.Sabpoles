using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.DependencyInjection;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Finds the types of mutation there are.
/// </summary>
public static class MutationTypes
{
    /// <summary>
    /// Every type here that's marked with <see cref="MutationAttribute"/>, in order of identifier. Not the founders', which never happens by chance.
    /// </summary>
    public static ImmutableArray<IMutationType> All { get; }
        = [.. new ServiceCollection().AddEntityTypes<IMutation, IMutationType>().Select(service => (IMutationType)service.ImplementationInstance!)];

    /// <summary>
    /// How mutations are saved: as whatever their constructors take, and the identifier of their type.
    /// </summary>
    /// <remarks>
    /// Strict about what it reads: anything missing, or that nothing here knows, is an error rather than being quietly lost.
    ///
    /// This goes by reflection, since source generation would need every class to be listed somewhere.
    /// </remarks>
    public static JsonSerializerOptions SerializerOptions { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,

        // So that it doesn't matter where in a mutation its type is.
        AllowOutOfOrderMetadataProperties = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RegisterTypes } },
    };

    private static void RegisterTypes(JsonTypeInfo info)
    {
        if (info.Type != typeof(IMutation)) return;

        info.PolymorphismOptions = new() { TypeDiscriminatorPropertyName = "type" };
        foreach (var type in All.Append(FounderMutation.Instance.Type)) info.PolymorphismOptions.DerivedTypes.Add(new(type.MutationClass, type.Identifier));
    }
}
