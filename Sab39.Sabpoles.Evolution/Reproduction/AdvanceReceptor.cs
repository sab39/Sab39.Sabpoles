using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// Whether another sabpole has lately tried to mate with this one and nothing came of it: 1 the moment that happens, fading to 0 within a few seconds.
/// </summary>
[Organ]
public sealed class AdvanceReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<AdvanceReceptor>, ISense
{
    public static string Name => "advance";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "advance";

    public static OrganId? BuiltInId => UniqueId;

    public static AdvanceReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.Advance;
}
