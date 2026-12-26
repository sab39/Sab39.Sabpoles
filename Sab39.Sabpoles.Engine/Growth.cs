namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The growth curve of a sabpole once it's born, and what growing costs, before birth or after.
/// </summary>
public static class Growth
{
    public static float Area(float radius) => float.Pi * radius * radius;

    /// <summary>
    /// The radius after growing for <paramref name="seconds"/>: covering the genome's growth rate's
    /// worth of the remaining way to adult size per second.
    /// </summary>
    /// <remarks>
    /// Exact rather than stepped, so the curve doesn't depend on the tick length.
    /// </remarks>
    public static float Grow(float radius, Genome genome, float seconds)
    {
        if (radius >= genome.AdultRadius) return radius;

        var remaining = genome.AdultRadius - radius;
        return genome.AdultRadius - (remaining * float.Exp(-genome.GrowthRate * seconds));
    }

    /// <summary>
    /// The energy it takes to grow from one radius to another.
    /// </summary>
    public static float Cost(World world, float from, float to) => world.Rules.GrowthCostPerArea * float.Max(0, Area(to) - Area(from));
}
