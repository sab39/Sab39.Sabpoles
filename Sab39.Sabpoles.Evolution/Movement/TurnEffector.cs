using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How hard a sabpole turns, from -1 to 1 for as hard as its <see cref="TailOrgan"/> can: positive is clockwise on screen.
/// </summary>
[Organ]
public sealed class TurnEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<TurnEffector>, IEffector
{
    public static string Name => "turn";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "turn";

    public static TurnEffector Create(OrganContext context) => new(context);
}
