using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// Which way the ground gets more nourished fastest: 0 straight ahead, up to 1 clockwise and down to -1 anticlockwise for right behind.
/// </summary>
[Organ]
public sealed class NourishmentReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<NourishmentReceptor>, IReceptor
{
    public static string Name => "nourishment";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "nourishment";

    public static NourishmentReceptor Create(OrganContext context) => new(context);
}
