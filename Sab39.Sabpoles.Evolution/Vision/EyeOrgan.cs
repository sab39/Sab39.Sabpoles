using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// An eye, which sees by the <see cref="RodsOrgan"/> and <see cref="ConeOrgan"/> that are part of it.
/// </summary>
[Organ]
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
    [Gene(Min = 5, Max = 100, DriftSize = 2)]
    public Gene Range { get; private init; }

    public static EyeOrgan Create(OrganContext context) => new(context);
}
