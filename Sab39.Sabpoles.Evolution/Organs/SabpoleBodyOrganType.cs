namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// The type of organ that a <see cref="SabpoleBody"/> is.
/// </summary>
public sealed class SabpoleBodyOrganType : IOrganType
{
    public static SabpoleBodyOrganType Instance { get; } = new();

    private SabpoleBodyOrganType() { }

    public string Identifier => typeof(SabpoleBody).FullName!;

    public string Name => "body";

    /// <summary>
    /// Makes a new body. It always has the same ID, and isn't part of anything, so it takes no notice of either being given.
    /// </summary>
    public IOrgan CreateOrgan(OrganId id, IOrgan? parent) => new SabpoleBody();

    public override string ToString() => Name;
}
