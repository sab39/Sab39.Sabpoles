using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// How willing a sabpole is to mother. 0 is average.
/// </summary>
[Organ]
public sealed class MotherEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<MotherEffector>, IEffector
{
    public static string Name => "mother";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "mother";

    public static OrganId? BuiltInId => UniqueId;

    public static MotherEffector Create(OrganContext context) => new(context);
}
