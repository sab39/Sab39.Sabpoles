using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What a newly evolved cone is tuned to.
/// </summary>
public sealed record NewCone(float Hue, float HueRelativity)
{
    /// <summary>
    /// Picks one at random: a third of the time each near the plants' green or meat's reddish brown and nearly absolute, and otherwise near the sabpole's own hue and nearly
    /// relative to it. It can still be anything, only less often the further it is from that.
    /// </summary>
    public static NewCone Pick(World world, float ownHue, Random random)
    {
        var focus = world.Get<VisionSettings>().NewConeFocus;
        var target = random.Next(3);
        var isRelative = target == 2;
        var side = random.NextSingle() < 0.5f ? 1 : -1;
        var hue = (target switch { 0 => world.Rules.PlantHue, 1 => world.Rules.CorpseHue, _ => ownHue }) + (side * nearZero() * 180);
        var off = nearZero();

        return new(Hues.Normalize(hue), isRelative ? 1 - off : off);

        float nearZero() => float.Pow(random.NextSingle(), focus);
    }
}
