using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// An organ that a mutation adds.
/// </summary>
/// <param name="Organ">The new organ's ID.</param>
/// <param name="Parent">The organ it's part of. If that isn't there, nor is this.</param>
/// <param name="Type">The type of organ it is.</param>
public sealed record OrganAddition(OrganId Organ, OrganId Parent, IOrganType Type)
{
    /// <summary>
    /// What its genes start as, by name. After that they're inherited, and drift, so this only counts for a sabpole that hasn't inherited any.
    /// </summary>
    public ImmutableDictionary<string, Gene> Genes { get; init; } = [];

    /// <summary>
    /// The same, with what one of the organ's genes starts as.
    /// </summary>
    public OrganAddition WithGene(string name, Gene gene)
        => Type.Genes.Any(type => type.Name == name)
            ? this with { Genes = Genes.SetItem(name, gene) }
            : throw new ArgumentException($"{Type.Identifier} has no gene called {name}.", nameof(name));

    /// <summary>
    /// Adds an organ to the body itself.
    /// </summary>
    public static OrganAddition Of<TOrgan>(OrganId organ)
        where TOrgan : class, IOrgan<TOrgan>
        => Of<TOrgan>(organ, SabpoleBody.UniqueId);

    /// <summary>
    /// Adds an organ to another.
    /// </summary>
    public static OrganAddition Of<TOrgan>(OrganId organ, OrganId parent)
        where TOrgan : class, IOrgan<TOrgan>
        => new(organ, parent, OrganType<TOrgan>.Instance);
}
