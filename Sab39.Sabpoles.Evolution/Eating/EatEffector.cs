using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How willing a sabpole is to eat. 0 is average.
/// </summary>
[Organ]
public sealed class EatEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<EatEffector>, IEffector
{
    public static string Name => "eat";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "eat";

    public static OrganId? BuiltInId => UniqueId;

    public static EatEffector Create(OrganContext context) => new(context);
}
