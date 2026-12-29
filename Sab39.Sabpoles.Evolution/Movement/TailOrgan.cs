using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// What a sabpole turns with, and a cheaper way than fins of holding still.
/// </summary>
/// <remarks>
/// It also turns a sabpole to face the way it's moving, whether it wants to or not, since that's the water dragging on it.
/// </remarks>
[Organ]
public sealed class TailOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<TailOrgan>
{
    public static string Name => "tail";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "tail";

    public static TailOrgan Create(OrganContext context) => new(context);
}
