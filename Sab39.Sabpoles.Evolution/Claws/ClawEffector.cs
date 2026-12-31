using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Claws;

/// <summary>
/// How far a claw is extended: -1 for withdrawn, 0 for half way, 1 for as far as it goes.
/// </summary>
[Organ]
public sealed class ClawEffector(OrganContext context) : OrganBase<ClawOrgan>(context), IOrgan<ClawEffector>, IEffector
{
    public static string Name => "claw extension";

    /// <summary>
    /// The ID that a claw's always has, since it only ever has one.
    /// </summary>
    public static OrganId GetId(OrganId claw) => $"{claw}/extension";

    public static ClawEffector Create(OrganContext context) => new(context);
}