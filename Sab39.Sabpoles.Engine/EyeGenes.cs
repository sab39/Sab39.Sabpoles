namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every gene each eye has: the traits, and a dimorphism gene for each. See <see cref="EyeGene"/>.
/// </summary>
/// <remarks>
/// Angles are in degrees, as hues are.
/// </remarks>
public static class EyeGenes
{
    /// <summary>
    /// Which way its field of view points, in degrees off straight ahead: negative to the left,
    /// positive to the right. It sits on the skin in that direction too.
    /// </summary>
    public static GeneDescriptor Direction { get; } = new(nameof(Direction), -180, 180, 3, isCircular: true);

    /// <summary>
    /// How wide its field of view is, in degrees.
    /// </summary>
    /// <remarks>
    /// Shown as how far the eyeball bulges out of the skin: further the wider.
    /// </remarks>
    public static GeneDescriptor FieldOfView { get; } = new(nameof(FieldOfView), 5, 360, 5);

    /// <summary>
    /// How far it can see, centre to centre, in world units.
    /// </summary>
    /// <remarks>
    /// Shown as the eyeball's size. Capped, since everything in range has to be looked at.
    /// </remarks>
    public static GeneDescriptor Range { get; } = new(nameof(Range), 5, 100, 2);

    /// <summary>
    /// How strongly its rods respond: colour-blind, to how much of anything is in view, whatever its
    /// hue and however grey.
    /// </summary>
    /// <remarks>
    /// Founders have none, so they see only through their cones. Shown, with
    /// <see cref="Cones"/>, as the iris's size, and as the share of it the pupil takes up.
    /// </remarks>
    public static GeneDescriptor Rods { get; } = new(nameof(Rods), 0, 2, 0.02f);

    /// <summary>
    /// How strongly its cones respond: to what's in view near <see cref="ConeHue"/>, in proportion
    /// to how saturated it is, so grey is invisible to them.
    /// </summary>
    /// <remarks>
    /// Shown, with <see cref="Rods"/>, as the iris's size.
    /// </remarks>
    public static GeneDescriptor Cones { get; } = new(nameof(Cones), 0, 2, 0.02f);

    /// <summary>
    /// The hue its cones are tuned to, in degrees round the colour wheel.
    /// </summary>
    /// <remarks>
    /// Founders' side eyes are tuned to the plants' green and their forward eye to their own
    /// violet. Shown as the iris's colour.
    /// </remarks>
    public static GeneDescriptor ConeHue { get; } = new(nameof(ConeHue), 0, 360, 10, isCircular: true);

    /// <summary>
    /// How quickly its cones lose sensitivity away from <see cref="ConeHue"/>, in degrees: the width
    /// of a Gaussian, so something this far off is seen at about a third strength, and twice as far
    /// at about a fiftieth.
    /// </summary>
    /// <remarks>
    /// Shown as how far the iris's colour sweeps round the colour wheel either side of its hue.
    /// </remarks>
    public static GeneDescriptor ConeHueWidth { get; } = new(nameof(ConeHueWidth), 5, 180, 3);

    /// <remarks>
    /// After the properties above, so they are initialized by the time it reads them.
    /// </remarks>
    public static GeneSet Set { get; } = new([Direction, FieldOfView, Range, Rods, Cones, ConeHue, ConeHueWidth]);
}
