using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What a newly evolved cone is tuned to.
/// </summary>
public sealed record NewCone(float Hue, float HueRelativity)
{
    /// <summary>
    /// Picks one at random: half the time near the plants' green and nearly absolute, and otherwise near the sabpole's own hue and nearly
    /// relative to it. It can still be anything, only less often the further it is from that.
    /// </summary>
    public static NewCone Pick(World world, float ownHue, Random random)
    {
        var focus = world.Get<VisionSettings>().NewConeFocus;
        var isRelative = random.NextSingle() < 0.5f;
        var side = random.NextSingle() < 0.5f ? 1 : -1;
        var hue = (isRelative ? ownHue : world.Rules.PlantHue) + (side * nearZero() * 180);
        var off = nearZero();

        return new(Hues.Normalize(hue), isRelative ? 1 - off : off);

        float nearZero() => float.Pow(random.NextSingle(), focus);
    }
}
