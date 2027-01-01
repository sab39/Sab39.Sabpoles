namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Which hue to put in the middle when showing what hues sabpoles are, so that most of them are near the middle and the gap between them is at the ends.
/// </summary>
/// <remarks>
/// Hues go round in a circle, so there isn't one place to cut it that suits every world, or even one world all the time. This goes by the average way round the circle that they are, which also puts the
/// fewest about opposite. It's smoothed over time so that it only drifts. How much each moment counts for depends on how much its hues agree, so one where they're all the way round hardly moves it.
/// </remarks>
public static class HueMiddles
{
    /// <summary>
    /// About how long it's smoothed over either way, in seconds.
    /// </summary>
    private const double Smoothing = 600;

    /// <summary>
    /// How far it has to get from the middle of a step before it moves on to another, in steps. More than half, so that it doesn't go back and forth between two.
    /// </summary>
    private const double Reluctance = 0.75;

    /// <summary>
    /// The step of <see cref="Spread.Hue"/> to put just past the middle at each of these times, which are in order.
    /// </summary>
    /// <param name="times">How long the world had been going, in seconds, and how many sabpoles there were at each step.</param>
    /// <param name="starting">The hue that they start from, which it stays at until there are any.</param>
    public static IReadOnlyList<int> Find(IReadOnlyList<(float Seconds, Tally Hues)> times, float starting)
    {
        if (times.Count == 0) return [];

        // Smoothed forwards and then backwards, so that it keeps up with them rather than trailing behind.
        var ways = new (double X, double Y)[times.Count];
        var way = WayOf(starting);
        for (var i = 0; i < ways.Length; i++)
        {
            way = Towards(way, GetAverage(times[i].Hues) ?? way, i == 0 ? 0 : times[i].Seconds - times[i - 1].Seconds);
            ways[i] = way;
        }

        for (var i = ways.Length - 2; i >= 0; i--) ways[i] = way = Towards(way, ways[i], times[i + 1].Seconds - times[i].Seconds);

        var middles = new int[ways.Length];
        var middle = (int)Math.Round(starting / Spread.HueStep);
        for (var i = 0; i < middles.Length; i++)
        {
            var place = Math.Atan2(ways[i].Y, ways[i].X) / Math.Tau * Spread.HueSteps;
            if (Math.Abs(Math.IEEERemainder(place - middle, Spread.HueSteps)) > Reluctance) middle = (int)Math.Round(place);
            middles[i] = middle = (middle + Spread.HueSteps) % Spread.HueSteps;
        }

        return middles;
    }

    private static (double X, double Y) Towards((double X, double Y) from, (double X, double Y) to, double seconds)
    {
        var kept = Math.Exp(-seconds / Smoothing);
        return ((from.X * kept) + (to.X * (1 - kept)), (from.Y * kept) + (to.Y * (1 - kept)));
    }

    /// <summary>
    /// The average way round the circle, which is shorter the less they agree, or null if there aren't any.
    /// </summary>
    private static (double X, double Y)? GetAverage(Tally hues)
    {
        if (hues.Total == 0) return null;

        var (x, y) = (0.0, 0.0);
        for (var step = 0; step < Spread.HueSteps; step++)
        {
            if (hues[step] is not (> 0 and var count)) continue;

            var way = WayOf((step + 0.5f) * Spread.HueStep);
            x += way.X * count;
            y += way.Y * count;
        }

        return (x / hues.Total, y / hues.Total);
    }

    private static (double X, double Y) WayOf(float hue)
    {
        var (sin, cos) = Math.SinCos(double.DegreesToRadians(hue));
        return (cos, sin);
    }
}
