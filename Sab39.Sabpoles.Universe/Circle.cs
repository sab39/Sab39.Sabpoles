namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Everything in the world is round, as far as the world is concerned.
/// </summary>
public static class Circle
{
    public static float Area(float radius) => float.Pi * radius * radius;

    /// <summary>
    /// The area that two circles have in common, with their middles this far apart.
    /// </summary>
    public static float Overlap(float r, float p, float distance)
    {
        if (distance >= r + p) return 0;
        if (distance <= float.Abs(r - p)) return Area(float.Min(r, p));

        // The two circular segments either side of the chord the circles cross at. The cosines are
        // clamped because rounding can take them just past ±1 when the circles barely touch or one
        // is barely inside the other, and the arccosine of that is NaN, which would poison
        // everything it went on to.
        var rAngle = float.Acos(float.Clamp(((distance * distance) + (r * r) - (p * p)) / (2 * distance * r), -1, 1));
        var pAngle = float.Acos(float.Clamp(((distance * distance) + (p * p) - (r * r)) / (2 * distance * p), -1, 1));

        return (r * r * (rAngle - (float.Sin(2 * rAngle) / 2))) + (p * p * (pAngle - (float.Sin(2 * pAngle) / 2)));
    }
}
