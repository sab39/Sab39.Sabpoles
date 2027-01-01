using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What organs have in common, for one that's always part of a <typeparamref name="TParent"/>.
/// </summary>
/// <remarks>
/// Most are part of the <see cref="SabpoleBody"/>. A derived class implements <see cref="IOrgan{TSelf}"/> as well, which this can't do
/// for it, since it has no way to leave the static members for a derived class to supply.
/// </remarks>
public abstract class OrganBase<TParent>(OrganContext context) : IOrgan
    where TParent : class, IOrgan
{
    private readonly List<IOrgan> children = [];

    public IOrganType Type { get; } = context.Type;

    public OrganId Id { get; } = context.Id;

    /// <inheritdoc cref="IOrgan.Parent"/>
    public TParent Parent { get; } = context.Parent as TParent
        ?? throw new ArgumentException($"{context.Id} has to be part of a {typeof(TParent)}, not {context.Parent?.Id.Value ?? "nothing"}.", nameof(context));

    IOrgan? IOrgan.Parent => Parent;

    public IReadOnlyList<IOrgan> Children => this.children;

    void IOrgan.AddChild(IOrgan child) => this.children.Add(child);
    void IOrgan.RemoveChild(IOrgan child) => this.children.Remove(child);

    /// <inheritdoc cref="IOrgan.GetGeneToPassOn"/>
    public virtual Gene GetGeneToPassOn(GeneType type, Gene gene) => gene;

    /// <inheritdoc cref="IOrgan.AdaptGeneToHue"/>
    public virtual Gene AdaptGeneToHue(GeneType type, Gene gene, float shift) => gene;

    /// <inheritdoc cref="IOrgan.Needs"/>
    public virtual IReadOnlyList<OrganId> Needs => [];

    /// <inheritdoc cref="IOrgan.IsUseless"/>
    public virtual bool IsUseless { get; internal set; }
}
