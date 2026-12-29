using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// What a sabpole swims with, and a dearer way than a tail of holding still.
/// </summary>
[Organ]
public sealed class FinsOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<FinsOrgan>
{
    public static string Name => "fins";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "fins";

    public static FinsOrgan Create(OrganContext context) => new(context);
}
