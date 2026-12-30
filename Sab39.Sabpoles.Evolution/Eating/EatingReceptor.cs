using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How fast a sabpole is eating: 0 for not at all, 1 for as fast as it can when it's young.
/// </summary>
[Organ]
public sealed class EatingReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<EatingReceptor>, ISense
{
    public static string Name => "eating";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "eating";

    public static OrganId? BuiltInId => UniqueId;

    public static EatingReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.EatingSpeed;
}
