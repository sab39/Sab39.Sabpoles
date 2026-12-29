using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// Has a gene of its own, to test that a derived class has it too.
/// </summary>
public abstract class TestGeneOrganBase(OrganContext context) : OrganBase<IOrgan>(context)
{
    [Gene(DriftSize = 1)]
    public Gene Inherited { get; private init; }
}

/// <summary>
/// An organ with genes that does nothing, and can be part of any other.
/// </summary>
[Organ]
public sealed class TestGeneOrgan(OrganContext context) : TestGeneOrganBase(context), IOrgan<TestGeneOrgan>
{
    public static string Name => "test organ with genes";

    [Gene(DriftSize = 1)]
    public Gene Declared { get; private init; }

    /// <summary>
    /// A gene that isn't passed on as it is, but negated.
    /// </summary>
    [Gene(DriftSize = 1)]
    public Gene Negated { get; private init; }

    public Gene NotAGene { get; private init; }

    public override Gene GetGeneToPassOn(GeneType type, Gene gene) => type.Name == nameof(Negated) ? gene with { Value = -gene.Value } : gene;

    public static TestGeneOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// Adds one of these with every gene starting at the same value.
    /// </summary>
    public static TestGeneOrgan Add(BodyBuilder builder, OrganId id, IOrgan parent, float value)
        => builder.AddOrgan<TestGeneOrgan>(id, parent, (nameof(Inherited), new(value)), (nameof(Declared), new(value)), (nameof(Negated), new(value)));
}
