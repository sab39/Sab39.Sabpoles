using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How fast a sabpole is turning: 1 for as fast as it can ask to clockwise, -1 for that anticlockwise.
/// </summary>
/// <remarks>
/// Every sabpole has this from the start.
/// </remarks>
[Organ]
public sealed class TurningSpeedReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<TurningSpeedReceptor>, ISense
{
    public static string Name => "turning speed";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "turning-speed";

    public static OrganId? BuiltInId => UniqueId;

    public static TurningSpeedReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole)
    {
        var fastest = sabpole.World.Get<MovementSettings>().MaxTurnSpeed;
        return fastest > 0 ? float.Clamp(sabpole.AngularVelocity / fastest, -1, 1) : 0;
    }
}
