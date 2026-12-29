using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// The type of organ that a <see cref="SabpoleBody"/> is.
/// </summary>
public sealed class SabpoleBodyOrganType : IOrganType
{
    public static SabpoleBodyOrganType Instance { get; } = new();

    private SabpoleBodyOrganType() { }

    public string Identifier => nameof(SabpoleBody);

    public string Name => "body";

    private readonly GeneProperties<SabpoleBody> genes = new();

    public IReadOnlyList<GeneType> Genes => this.genes.Types;

    public SabpoleBody CreateBody(IReadOnlyDictionary<GeneId, Gene> genes)
    {
        SabpoleBody body = new();
        this.genes.Set(body, genes);

        return body;
    }

    /// <summary>
    /// Makes a new body. It always has the same ID, and isn't part of anything, so it takes no notice of either being given.
    /// </summary>
    IOrgan IOrganType.CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes) => CreateBody(genes);

    void IOrganType.SetGenes(IOrgan organ, IReadOnlyDictionary<GeneId, Gene> genes) => this.genes.Set((SabpoleBody)organ, genes);

    public override string ToString() => Name;
}
