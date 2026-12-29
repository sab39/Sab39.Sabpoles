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
