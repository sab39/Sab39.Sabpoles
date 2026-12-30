using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// How mating last went: 1 the moment it works and -1 the moment it fails, fading to 0 within a few seconds.
/// </summary>
[Organ]
public sealed class MatingReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<MatingReceptor>, ISense
{
    public static string Name => "mating";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "mating";

    public static OrganId? BuiltInId => UniqueId;

    public static MatingReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.MatingFeeling;
}
