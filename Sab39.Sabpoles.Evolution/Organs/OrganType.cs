using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// The type of organ that <typeparamref name="TOrgan"/> is, which goes by its static members.
/// </summary>
/// <remarks>
/// Not sealed, so that a type of organ can derive its own from this and override whatever it needs to. It says so
/// with <see cref="OrganAttribute{TOrganType}"/>.
/// </remarks>
public class OrganType<TOrgan> : EntityTypeBase<TOrgan, IOrgan, IOrganType>, IOrganType
    where TOrgan : class, IOrgan<TOrgan>
{
    /// <summary>
    /// For <see cref="IOrgan{TSelf}"/> and derived classes. Anything else wants the one that's already there.
    /// </summary>
    protected internal OrganType() { }

    private readonly GeneProperties<TOrgan> genes = new();

    public IReadOnlyList<GeneType> Genes => this.genes.Types;

    /// <inheritdoc cref="IOrganType.CreateOrgan"/>
    public virtual TOrgan CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes)
    {
        var organ = TOrgan.Create(new(this, id, parent));
        this.genes.Set(organ, genes);

        return organ;
    }

    void IOrganType.SetGenes(IOrgan organ, IReadOnlyDictionary<GeneId, Gene> genes) => this.genes.Set((TOrgan)organ, genes);

    IOrgan IOrganType.CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes) => CreateOrgan(id, parent, genes);
}
