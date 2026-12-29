using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How fast a sabpole wants to turn, from -1 to 1: positive is clockwise on screen.
/// </summary>
/// <remarks>
/// That's the speed it aims for, not how hard it pushes, which is as hard as that takes and its <see cref="TailOrgan"/> can.
/// </remarks>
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
