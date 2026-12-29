using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One of a sabpole's eyes: where it looks, how strong its rods are, and its cones. Read out of its <see cref="EyeOrgan"/> once, since
/// vision needs it for everything in view.
/// </summary>
public sealed class Eye
{
    public Eye(EyeOrgan organ)
    {
        Direction = organ.Direction.Value;
        FieldOfView = organ.FieldOfView.Value;
        Range = organ.Range.Value;

        var rods = organ.GetOrgan<RodsOrgan>();
        List<ConeOrgan> cones = [.. organ.GetOrgans<ConeOrgan>()];

        HasRods = rods is not null;
        Rods = rods?.Strength.Value ?? 0;
        Cones = [.. cones.Select(cone => new Cone(cone.Strength.Value, cone.Hue.Value, cone.HueWidth.Value))];
        Sensors = rods is null ? [.. cones.Select(cone => cone.Id)] : [rods.Id, .. cones.Select(cone => cone.Id)];
    }

    /// <summary>
    /// The IDs of its rods, if it has any, and then of each of its cones in the order of <see cref="Cones"/>.
    /// </summary>
    public ImmutableArray<OrganId> Sensors { get; }

    /// <inheritdoc cref="EyeOrgan.Direction"/>
    public float Direction { get; }

    /// <inheritdoc cref="EyeOrgan.FieldOfView"/>
    public float FieldOfView { get; }

    /// <inheritdoc cref="EyeOrgan.Range"/>
    public float Range { get; }

    public bool HasRods { get; }

    /// <summary>
    /// How strong its rods are, or 0 without any.
    /// </summary>
    public float Rods { get; }

    public ImmutableArray<Cone> Cones { get; }

    /// <summary>
    /// One of an eye's cones: see <see cref="ConeOrgan"/>.
    /// </summary>
    public sealed record Cone(float Strength, float Hue, float HueWidth);
}
