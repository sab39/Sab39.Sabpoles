namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// How sabpoles come by their colours. A hue is in degrees round the colour wheel, from 0 up to 360.
/// </summary>
public static class Hues
{
    /// <summary>
    /// The hue of a sabpole with no mutations.
    /// </summary>
    public const float Starting = 270;

    /// <summary>
    /// The standard deviation of how much an ordinary mutation changes hue, in degrees, and of how much each sabpole's own hue differs from what its
    /// mutations make it.
    /// </summary>
    /// <remarks>
    /// The same for both, so that a difference of only a couple of mutations generally isn't noticeable. Each type of mutation changes it by more or less the more or less it matters: see <see cref="Mutations.IMutationType.DistanceWeight"/>.
    /// </remarks>
    public const float ShiftSize = 10;

    /// <summary>
    /// A random change in hue, in degrees either way.
    /// </summary>
    public static float RandomShift(Random random) => random.NextGaussian() * ShiftSize;

    /// <summary>
    /// Brings a hue back round into range.
    /// </summary>
    public static float Normalize(float hue) => hue is >= 0 and < 360 ? hue : ((hue % 360) + 360) % 360;

    /// <summary>
    /// How far it is from one hue to another, the short way round: from -180 to 180.
    /// </summary>
    public static float GetOffset(float from, float to) => Normalize(to - from + 180) - 180;
}
