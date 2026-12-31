using System.Reflection;

using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Universe;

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
    protected internal OrganType()
    {
        this.hasCosts = new(FindCosts);
    }

    private readonly GeneProperties<TOrgan> genes = new();

    public IReadOnlyList<GeneType> Genes => this.genes.Types;

    /// <inheritdoc cref="IOrganType.CreateOrgan"/>
    public virtual TOrgan CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes)
    {
        var organ = TOrgan.Create(new(this, id, parent));
        this.genes.Set(organ, genes);

        return organ;
    }

    public virtual float GetDriftSize(World world, GeneType gene) => TOrgan.GetDriftSize(world, gene);

    public virtual bool IsDriftless(GeneType type, Gene gene) => TOrgan.IsDriftless(type, gene);

    public IReadOnlyList<OrganState> State { get; } = OrganState.FindAll(typeof(TOrgan));

    public virtual OrganId? BuiltInId => TOrgan.BuiltInId;

    public virtual IReadOnlyList<OrganMeasure> Measures => TOrgan.Measures;

    /// <remarks>
    /// Most types cost nothing, so it's worth knowing which do. It's any that says anything about it, or that has a type of its own that might.
    /// </remarks>
    public bool HasCosts => this.hasCosts.Value;

    private readonly Lazy<bool> hasCosts;

    private bool FindCosts()
        => GetType() != typeof(OrganType<TOrgan>) || costMembers.Any(name => typeof(TOrgan).GetMethod(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy) is not null);

    private static readonly string[] costMembers = [nameof(GetUpkeep), nameof(TakeExertion), nameof(GetFullExertion), nameof(GetComplexity), nameof(GetExtraWeight)];

    public virtual Type CostGroup => TOrgan.CostGroup;

    public virtual EnergyUse UpkeepUse => TOrgan.UpkeepUse;

    public virtual OrganUpkeep GetUpkeep(OrganCostContext context) => TOrgan.GetUpkeep(context);

    public virtual EnergyUse ExertionUse => TOrgan.ExertionUse;

    public virtual float TakeExertion(OrganCostContext context) => TOrgan.TakeExertion(context);

    public virtual float GetFullExertion(OrganCostContext context) => TOrgan.GetFullExertion(context);

    public virtual float GetComplexity(OrganCostContext context) => TOrgan.GetComplexity(context);

    public virtual float GetExtraWeight(OrganCostContext context) => TOrgan.GetExtraWeight(context);

    void IOrganType.SetGenes(IOrgan organ, IReadOnlyDictionary<GeneId, Gene> genes) => this.genes.Set((TOrgan)organ, genes);

    IOrgan IOrganType.CreateOrgan(OrganId id, IOrgan? parent, IReadOnlyDictionary<GeneId, Gene> genes) => CreateOrgan(id, parent, genes);
}
