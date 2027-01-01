using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// One particular organ, of any type.
/// </summary>
/// <remarks>
/// It belongs to a living sabpole, which has organs of its own made for it by <see cref="BodyBuilder"/>.
///
/// Organs usually derive from <see cref="OrganBase{TParent}"/> and implement <see cref="IOrgan{TSelf}"/>. One that implements only this has to supply its own
/// <see cref="IOrganType"/>.
/// </remarks>
public interface IOrgan : IEntity<IOrgan, IOrganType>
{
    OrganId Id { get; }

    /// <summary>
    /// The organ it's part of, or null for the <see cref="SabpoleBody"/>.
    /// </summary>
    IOrgan? Parent { get; }

    /// <summary>
    /// The organs that are part of this one, not counting any that are part of those.
    /// </summary>
    IReadOnlyList<IOrgan> Children { get; }

    /// <summary>
    /// Adds an organ that's been made to be part of this one. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    void AddChild(IOrgan child);

    /// <summary>
    /// Removes an organ that's part of this one. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    void RemoveChild(IOrgan child);

    /// <summary>
    /// What a child gets from this parent for one of this organ's genes. Usually that's just what it inherited itself.
    /// </summary>
    /// <param name="type">Which gene.</param>
    /// <param name="gene">What it inherited itself.</param>
    Gene GetGeneToPassOn(GeneType type, Gene gene) => gene;

    /// <summary>
    /// What one of this organ's genes becomes in a sabpole whose hue is different from this one's. Usually that makes no difference.
    /// </summary>
    /// <param name="type">Which gene.</param>
    /// <param name="gene">What it is to begin with.</param>
    /// <param name="shift">How different the hue is, in degrees either way.</param>
    Gene AdaptGeneToHue(GeneType type, Gene gene, float shift) => gene;

    /// <summary>
    /// Other organs that this can't be there without, apart from its <see cref="Parent"/>. If one of them is removed, so is this.
    /// </summary>
    IReadOnlyList<OrganId> Needs => [];

    /// <summary>
    /// Whether this can't do anything as things are, because of what else there is or isn't. If so it might as well not be there, and hardly any mutations happen
    /// to it (see <see cref="IMutationType.HappensToUseless"/>), but it could still come to be of use.
    /// </summary>
    bool IsUseless => false;
}

/// <summary>
/// One particular organ, and in its static members, what's true of every organ of its type.
/// </summary>
/// <remarks>
/// A type that needs more than the static members allow can have an <see cref="OrganType{TOrgan}"/> of its own: see
/// <see cref="OrganAttribute{TOrganType}"/>.
/// </remarks>
public interface IOrgan<TSelf> : IOrgan, IEntity<TSelf, IOrgan, IOrganType>
    where TSelf : class, IOrgan<TSelf>
{
    /// <summary>
    /// Makes a new organ of this type.
    /// </summary>
    static abstract TSelf Create(OrganContext context);

    /// <inheritdoc cref="IOrganType.BuiltInId"/>
    static virtual OrganId? BuiltInId => null;

    /// <inheritdoc cref="IOrganType.Measures"/>
    static virtual IReadOnlyList<OrganMeasure> Measures => [];

    /// <inheritdoc cref="IOrganType.GetDriftSize"/>
    static virtual float GetDriftSize(World world, GeneType gene) => gene.DriftSize;

    /// <inheritdoc cref="IOrganType.IsDriftless"/>
    static virtual bool IsDriftless(GeneType type, Gene gene) => false;

    // What they cost. A base class can say for everything that derives from it.

    /// <inheritdoc cref="IOrganType.CostGroup"/>
    static virtual Type CostGroup => typeof(TSelf);

    /// <inheritdoc cref="IOrganType.UpkeepUse"/>
    static virtual EnergyUse UpkeepUse => EnergyUse.Upkeep;

    /// <inheritdoc cref="IOrganType.GetUpkeep"/>
    static virtual OrganUpkeep GetUpkeep(OrganCostContext context) => default;

    /// <inheritdoc cref="IOrganType.ExertionUse"/>
    static virtual EnergyUse ExertionUse => EnergyUse.Upkeep;

    /// <inheritdoc cref="IOrganType.TakeExertion"/>
    static virtual float TakeExertion(OrganCostContext context) => 0;

    /// <inheritdoc cref="IOrganType.GetFullExertion"/>
    static virtual float GetFullExertion(OrganCostContext context) => 0;

    /// <inheritdoc cref="IOrganType.GetComplexity"/>
    static virtual float GetComplexity(OrganCostContext context) => 0;

    /// <inheritdoc cref="IOrganType.GetExtraWeight"/>
    static virtual float GetExtraWeight(OrganCostContext context) => 0;

    static IOrganType IEntity<TSelf, IOrgan, IOrganType>.CreateDefaultType() => new OrganType<TSelf>();
}
