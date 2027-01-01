using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What eyes cost, and what new ones are like.
/// </summary>
[Settings]
public sealed class VisionSettings
{
    /// <summary>
    /// How much having one eye adds to the cost of staying alive, as a fraction of what only being alive costs. Each
    /// eye after it adds more: see <see cref="EyeCostGrowth"/>.
    /// </summary>
    [Rule("Energy and aging")]
    public float EyeUpkeep { get; set; } = 0.1f;

    /// <summary>
    /// How many times as much each eye costs as the one before it, in staying alive, in how long a child with it is
    /// carried and in giving birth to it.
    /// </summary>
    /// <remarks>
    /// At 2, two eyes cost 3 times what one does, three cost 7 times and four 15 times.
    /// </remarks>
    [Rule("Energy and aging", Min = 1)]
    public float EyeCostGrowth { get; set; } = 2;

    /// <summary>
    /// How much rarer another eye is for each one a child has already, whether it's new or from one splitting: 2 to
    /// the power of this many times rarer. At 1, each halves the chance, and at 0, they make no difference.
    /// </summary>
    [Rule("New eyes")]
    public float EyeRarityExponent { get; set; } = 1;

    /// <summary>
    /// The chance that what a new eye starts with, or an eye gains, is rods rather than a cone.
    /// </summary>
    [Rule("New eyes", Max = 1)]
    public float NewSensorRodsChance { get; set; } = 1f / 3;

    /// <summary>
    /// How strong newly evolved rods or a newly evolved cone are.
    /// </summary>
    /// <remarks>
    /// Not weak, since it's their connection to the brain that starts weak.
    /// </remarks>
    [Rule("New eyes")]
    public float NewSensorStrength { get; set; } = 1;

    /// <summary>
    /// How closely newly evolved cones keep to being near the plants' green or meat's reddish brown and absolute, or near the
    /// sabpole's own hue and relative.
    /// </summary>
    /// <remarks>
    /// How far off each is, out of the furthest it could be, is a number picked evenly from 0 to 1 to the
    /// power of this. So at 1 it could as easily be anything, and the higher the closer.
    /// </remarks>
    [Rule("New eyes")]
    public float NewConeFocus { get; set; } = 4;

    /// <summary>
    /// The <see cref="ConeOrgan.HueWidth"/> of a newly evolved cone.
    /// </summary>
    [Rule("New eyes")]
    public float NewConeHueWidth { get; set; } = 40;

    /// <summary>
    /// How closely newly evolved eyes keep to looking straight ahead.
    /// </summary>
    /// <remarks>
    /// As <see cref="NewConeFocus"/> is for hues. At 3, half are within 23 degrees of straight ahead and
    /// about a fifth look more backwards than forwards.
    /// </remarks>
    [Rule("New eyes")]
    public float NewEyeFocus { get; set; } = 3;

    /// <summary>
    /// The <see cref="EyeOrgan.FieldOfView"/> of a newly evolved eye.
    /// </summary>
    [Rule("New eyes")]
    public float NewEyeFieldOfView { get; set; } = 90;

    /// <summary>
    /// The <see cref="EyeOrgan.Range"/> of a newly evolved eye.
    /// </summary>
    [Rule("New eyes")]
    public float NewEyeRange { get; set; } = 80;

    /// <summary>
    /// Every dimorphism gene of a newly evolved eye or cone.
    /// </summary>
    [Rule("New eyes", Max = 1)]
    public float NewDimorphism { get; set; } = 0.5f;
}
