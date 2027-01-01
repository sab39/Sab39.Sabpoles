using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How full of energy a sabpole is, counting what's in its stomach: -1 empty, 0 half full, 1 full or more. See <see cref="Sabpole.ReserveFraction"/>.
/// </summary>
[Organ]
public sealed class EnergyReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<EnergyReceptor>, ISense
{
    public static string Name => "energy";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "energy";

    public static OrganId? BuiltInId => UniqueId;

    public static EnergyReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => (2 * sabpole.ReserveFraction) - 1;
}
