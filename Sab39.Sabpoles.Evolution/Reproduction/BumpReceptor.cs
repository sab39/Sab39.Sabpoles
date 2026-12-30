using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// Whether a sabpole has bumped into another lately: 1 the moment they touch, fading to 0 within a few seconds.
/// </summary>
[Organ]
public sealed class BumpReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<BumpReceptor>, ISense
{
    public static string Name => "bump";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "bump";

    public static OrganId? BuiltInId => UniqueId;

    public static BumpReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.Bump;
}
