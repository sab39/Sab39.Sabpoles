namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What having more of something costs: more for each bit than for the one before it.
/// </summary>
/// <remarks>
/// Each thing goes by its own amount alone, so having a lot of one doesn't make another any dearer. The curve
/// is exponential, but starts out all but straight, so the first of anything is cheap.
///
/// Eyes have a curve of their own: see <see cref="Anatomy.EyeBurden"/>.
/// </remarks>
public static class SuperLinear
{
    /// <summary>
    /// The furthest up the curve it goes, as a multiple of where it gets steep. Nothing could live anywhere near
    /// this, but further up the numbers would get too big to work with.
    /// </summary>
    private const float Furthest = 10;

    /// <summary>
    /// What an amount counts as for what it costs: about itself while it's well below
    /// <paramref name="steepAt"/>, 1.7 times that much there, and 3.2 times at twice that.
    /// </summary>
    public static float Of(float amount, float steepAt) => steepAt * (float.Exp(float.Min(Furthest, amount / steepAt)) - 1);

    /// <summary>
    /// How many times what it would otherwise be using something costs, for having this much of it.
    /// </summary>
    public static float PerUse(float amount, float steepAt) => amount > 0 ? Of(amount, steepAt) / amount : 1;
}
