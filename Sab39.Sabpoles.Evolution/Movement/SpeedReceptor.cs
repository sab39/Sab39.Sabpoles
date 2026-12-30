using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How fast a sabpole is moving over the ground, whichever way it's facing: 0 when it's still, and nearer 1 the faster it goes.
/// </summary>
/// <remarks>
/// Every sabpole has this from the start.
/// </remarks>
[Organ]
public sealed class SpeedReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<SpeedReceptor>, ISense
{
    public static string Name => "speed";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "speed";

    public static OrganId? BuiltInId => UniqueId;

    public static SpeedReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => 1 - float.Exp(-sabpole.Velocity.Length() / sabpole.World.Get<MovementSettings>().NoticeableSpeed);
}
