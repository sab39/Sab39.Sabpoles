namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every gene each eye has apart from its cones': the traits, and a dimorphism gene for each. See
/// <see cref="EyeGene"/>.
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
    /// An eye can be without them, and founders' are. Whether they're gained or lost is decided for the
    /// whole child, with cones: see <see cref="Brains.BrainBlueprint"/>. Shown, with the cones, as the
    /// iris's size, and as the share of it the pupil takes up.
    /// </remarks>
    public static GeneDescriptor Rods { get; } = new(nameof(Rods), 0, 2, 0.02f, smallest: 0.1f, comesAndGoes: false);

    /// <remarks>
    /// After the properties above, so they are initialized by the time it reads them.
    /// </remarks>
    public static GeneSet Set { get; } = new([Direction, FieldOfView, Range, Rods]);
}

/// <summary>
/// Every gene each cone in an eye has: the traits, and a dimorphism gene for each. See
/// <see cref="ConeGene"/>.
/// </summary>
public static class ConeGenes
{
    /// <summary>
    /// How strongly it responds: to what's in view near <see cref="Hue"/>, in proportion to how
    /// saturated it is, so grey is invisible to it.
    /// </summary>
    /// <remarks>
    /// Never nothing: a cone is there, at least this strong, or it isn't. Shown, with the rods, as the
    /// iris's size.
    /// </remarks>
    public static GeneDescriptor Strength { get; } = new(nameof(Strength), 0.1f, 2, 0.02f);

    /// <summary>
    /// The hue it's tuned to, in degrees round the colour wheel.
    /// </summary>
    /// <remarks>
    /// Founders' side eyes are tuned to the plants' green and their forward eye to their own
    /// violet. Shown as the iris's colour.
    /// </remarks>
    public static GeneDescriptor Hue { get; } = new(nameof(Hue), 0, 360, 10, isCircular: true);

    /// <summary>
    /// How quickly it loses sensitivity away from <see cref="Hue"/>, in degrees: the width of a
    /// Gaussian, so something this far off is seen at about a third strength, and twice as far at
    /// about a fiftieth.
    /// </summary>
    /// <remarks>
    /// Shown as how far the iris's colour sweeps round the colour wheel either side of its hue.
    /// </remarks>
    public static GeneDescriptor HueWidth { get; } = new(nameof(HueWidth), 5, 180, 3);

    /// <summary>
    /// How far <see cref="Hue"/> is relative to the sabpole's own: 0 for not at all, 1 for entirely.
    /// </summary>
    /// <remarks>
    /// Only matters to how it's inherited: a child's cone hue shifts by this much of the way its own
    /// hue has shifted from its parent's. See <see cref="ConeGene.Shifted"/>.
    /// </remarks>
    public static GeneDescriptor HueRelativity { get; } = new(nameof(HueRelativity), 0, 1, 0.02f);

    /// <remarks>
    /// After the properties above, so they are initialized by the time it reads them.
    /// </remarks>
    public static GeneSet Set { get; } = new([Strength, Hue, HueWidth, HueRelativity]);
}
