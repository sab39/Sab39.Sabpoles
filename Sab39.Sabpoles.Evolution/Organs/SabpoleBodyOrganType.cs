using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// The type of organ that a <see cref="SabpoleBody"/> is, and what having any body at all costs.
/// </summary>
public sealed class SabpoleBodyOrganType : IOrganType
{
    public static SabpoleBodyOrganType Instance { get; } = new();

    private SabpoleBodyOrganType() { }

    public string Identifier => nameof(SabpoleBody);

    public string Name => "body";

    private readonly GeneProperties<SabpoleBody> genes = new();

    public IReadOnlyList<GeneType> Genes => this.genes.Types;

    public IReadOnlyList<OrganState> State { get; } = OrganState.FindAll(typeof(SabpoleBody));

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

    /// <summary>
    /// Only being alive, and being able to eat, which costs less the less willing it is to, though never nothing. One that hasn't been born isn't willing to yet.
    /// </summary>
    public OrganUpkeep GetUpkeep(OrganCostContext context)
    {
        var rules = context.World.Get<EatingSettings>();
        var willingness = context.Sabpole is null ? 0 : context.Body.WillingnessToEat;
        var eating = rules.EatingUpkeep * SuperLinear.Of(context.Body.EatingEfficiency.Value, rules.SteepEating) * float.Lerp(rules.LeastEatingUpkeep, 1, willingness);

        return new(context.World.Get<BodySettings>().RestingCostPerArea * (1 + eating));
    }

    /// <summary>
    /// Being able to hold more energy makes it heavier.
    /// </summary>
    public float GetExtraWeight(OrganCostContext context) => context.World.Get<BodySettings>().StorageMass * (context.Body.EnergyStorage.Value - 1);

    public override string ToString() => Name;
}
