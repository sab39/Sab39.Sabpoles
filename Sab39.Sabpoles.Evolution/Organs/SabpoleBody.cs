namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A whole sabpole's body, which every other organ is part of, or part of an organ that is.
/// </summary>
/// <remarks>
/// Every sabpole has one, without any mutation adding it, so its type isn't registered with the rest.
/// </remarks>
public sealed class SabpoleBody : IOrgan
{
    private readonly List<IOrgan> children = [];

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "body";

    public IOrganType Type => SabpoleBodyOrganType.Instance;

    public OrganId Id => UniqueId;

    IOrgan? IOrgan.Parent => null;

    public IReadOnlyList<IOrgan> Children => this.children;

    void IOrgan.AddChild(IOrgan child) => this.children.Add(child);
}
