using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// One of an eye's cones, which responds to what's in view that's near its own hue, less the greyer that is.
/// </summary>
[Organ]
public sealed class ConeOrgan(OrganContext context) : SensorBase(context), IOrgan<ConeOrgan>
{
    private const float StartingHueWidth = 40;

    public static string Name => "cone";

    /// <summary>
    /// The hue it's tuned to.
    /// </summary>
    [Gene(Min = 0, Max = 360, DriftSize = 10, IsCircular = true)]
    public Gene Hue { get; private init; }

    /// <summary>
    /// How quickly it loses sensitivity away from <see cref="Hue"/>, in degrees: the width of a Gaussian.
    /// </summary>
    [Gene(Min = 5, Max = 180, DriftSize = 3)]
    public Gene HueWidth { get; private init; }

    /// <summary>
    /// How far <see cref="Hue"/> is relative to the sabpole's own: 0 for not at all, 1 for entirely.
    /// </summary>
    /// <remarks>
    /// So at 1, one that's tuned to its own kind stays tuned to its own kind as they change colour.
    /// </remarks>
    [Gene(Min = 0, Max = 1, DriftSize = 0.02f)]
    public Gene HueRelativity { get; private init; }

    public override Gene AdaptGeneToHue(GeneType type, Gene gene, float shift)
        => type.Name == nameof(Hue) ? gene with { Value = type.Normalize(gene.Value + (shift * HueRelativity.Value)) } : gene;

    public static ConeOrgan AddTo(EyeOrgan eye, OrganId id, NewCone cone, BodyBuilder builder)
        => builder.AddOrgan<ConeOrgan>(
            id,
            eye,
            (nameof(Strength), new(StartingStrength)),
            (nameof(Hue), new(cone.Hue)),
            (nameof(HueWidth), new(StartingHueWidth)),
            (nameof(HueRelativity), new(cone.HueRelativity)));

    public static ConeOrgan Create(OrganContext context) => new(context);
}
