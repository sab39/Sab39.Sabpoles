using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// How willing a sabpole is to father. 0 is average.
/// </summary>
[Organ]
public sealed class FatherEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<FatherEffector>, IEffector
{
    public static string Name => "father";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "father";

    public static OrganId? BuiltInId => UniqueId;

    public static FatherEffector Create(OrganContext context) => new(context);
}
