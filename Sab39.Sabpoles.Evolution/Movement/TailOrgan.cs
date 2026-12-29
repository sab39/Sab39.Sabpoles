using Sab39.Sabpoles.Evolution.Genes;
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

    /// <summary>
    /// How long it is. That's how hard it can turn, and how strongly it turns a sabpole to face the way it's moving.
    /// </summary>
    [Gene(Min = Shortest, Max = 3, DriftSize = 0.1f)]
    public Gene Length { get; private init; }

    public const float Shortest = 0.6f;

    public static TailOrgan Create(OrganContext context) => new(context);
}
