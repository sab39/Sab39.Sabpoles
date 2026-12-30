using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// The growth curve of a sabpole once it's born, and what growing costs, before birth or after.
/// </summary>
public static class Growth
{
    /// <summary>
    /// The radius after growing for <paramref name="seconds"/>: covering its growth rate's
    /// worth of the remaining way to adult size per second.
    /// </summary>
    /// <remarks>
    /// Exact rather than stepped, so the curve doesn't depend on the tick length.
    /// </remarks>
    public static float Grow(float radius, SabpoleBody body, float seconds)
    {
        var adult = body.AdultRadius.Value;
        return radius >= adult ? radius : adult - ((adult - radius) * float.Exp(-body.GrowthRate.Value * seconds));
    }

    /// <summary>
    /// The energy it takes to grow from one radius to another.
    /// </summary>
    public static float Cost(World world, float from, float to) => world.Get<BodySettings>().GrowthCostPerArea * float.Max(0, Circle.Area(to) - Circle.Area(from));
}
