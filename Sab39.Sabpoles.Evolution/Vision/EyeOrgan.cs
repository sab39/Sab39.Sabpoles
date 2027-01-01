using System.Numerics;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// An eye, which sees by the <see cref="RodsOrgan"/> and <see cref="ConeOrgan"/> that are part of it, and has an <see cref="EyeDirectionReceptor"/> for where that is.
/// </summary>
[Organ<EyeOrganType>]
public sealed class EyeOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<EyeOrgan>
{
    public static string Name => "eye";

    /// <summary>
    /// Which way it looks, in degrees off straight ahead: negative to the left, positive to the right.
    /// </summary>
    [Gene(Min = -180, Max = 180, DriftSize = 3, IsCircular = true)]
    public Gene Direction { get; private init; }

    /// <summary>
    /// How wide its field of view is, in degrees.
    /// </summary>
    [Gene(Min = 5, Max = 360, DriftSize = 5)]
    public Gene FieldOfView { get; private init; }

    /// <summary>
    /// How far it can see, in world units.
    /// </summary>
    [Gene(Min = 5, Max = 150, DriftSize = 2)]
    public Gene Range { get; private init; }

    /// <summary>
    /// Its rods and cones. Only for once it's been born, since they can't change after that.
    /// </summary>
    internal SensorBase[] Sensors => field ??= [.. Children.OfType<SensorBase>()];

    /// <summary>
    /// Which way what it saw the last time its sabpole looked was, in the world, however long that is, or zero if it saw nothing: see <see cref="EyeOrganType"/>.
    /// </summary>
    public Vector2 Source { get; internal set; }

    /// <summary>
    /// How many eyes a sabpole has, of those that have any.
    /// </summary>
    public static OrganMeasure Count { get; } = new("eyes", "Eyes", body => body.GetOrgans<EyeOrgan>().Count() is > 0 and var count ? count : null)
    {
        IsWhole = true,
        Note = "How many each has, of those with any.",
    };

    public static IReadOnlyList<OrganMeasure> Measures => [Count];

    public static EyeOrgan Create(OrganContext context) => new(context);
}
