namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What a newly evolved cone is tuned to.
/// </summary>
public sealed record NewCone(float Hue, float HueRelativity)
{
    /// <summary>
    /// The hue of plants, the same as in the engine's rules.
    /// </summary>
    private const float PlantHue = 101;

    /// <summary>
    /// How closely it keeps to what it's likeliest to be. At 1 it could as easily be anything.
    /// </summary>
    private const float Focus = 4;

    /// <summary>
    /// Picks one at random: half the time near the plants' green and nearly absolute, and otherwise near the sabpole's own hue and nearly
    /// relative to it. It can still be anything, only less often the further it is from that.
    /// </summary>
    public static NewCone Pick(float ownHue, Random random)
    {
        var isRelative = random.NextSingle() < 0.5f;
        var side = random.NextSingle() < 0.5f ? 1 : -1;
        var hue = (isRelative ? ownHue : PlantHue) + (side * nearZero() * 180);
        var off = nearZero();

        return new(Hues.Normalize(hue), isRelative ? 1 - off : off);

        float nearZero() => float.Pow(random.NextSingle(), Focus);
    }
}
