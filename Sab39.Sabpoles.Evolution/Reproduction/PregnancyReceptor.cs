using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// How far along a pregnancy is: 0 for a sabpole that isn't pregnant, up to 1 for one that's about to give birth.
/// </summary>
[Organ]
public sealed class PregnancyReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<PregnancyReceptor>, ISense
{
    public static string Name => "pregnancy";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "pregnancy";

    public static OrganId? BuiltInId => UniqueId;

    public static PregnancyReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.Pregnancy?.Grown ?? 0;
}
