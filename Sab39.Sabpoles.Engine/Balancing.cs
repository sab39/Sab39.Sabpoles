using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Tips the scales to keep a world's population in range: makes energy scarcer when it's heading for too many sabpoles, and more
/// plentiful when it's heading for too few.
/// </summary>
/// <remarks>
/// It goes by where the population is heading rather than where it is, since hunger takes a while to do anything: how many there
/// are now, if they went on being born and dying as they lately have for <see cref="WorldRules.BalancingLookAhead"/>. So
/// it lets a population be that's high but falling, and brakes one that's still low but booming.
///
/// There are two parts to it. One pushes straight away, and lets go as soon as the population is heading for somewhere in range. By itself
/// that leaves a world that needs a constant push sitting just outside. The other, <see cref="Standing"/>, builds up slowly for
/// as long as it's heading out of range, and stays as it is while it isn't. So it ends up at whatever the world needs.
///
/// Founders don't count towards how fast it's growing, or a new world would seem to be booming while it was being founded.
/// </remarks>
public sealed class Balancing
{
    /// <summary>
    /// How fast the population has lately been growing, from births and deaths alone, as a fraction of itself per second.
    /// </summary>
    public float Growth { get; private set; }

    /// <summary>
    /// The part that builds up slowly: how many times as plentiful as usual it makes energy.
    /// </summary>
    public float Standing { get; private set; } = 1;

    /// <summary>
    /// How many times as plentiful as usual energy is, both parts together. 1 if <see cref="WorldRules.BalancingStrength"/> is 0.
    /// </summary>
    public float Plenty { get; private set; } = 1;

    /// <summary>
    /// Works out how plentiful energy should be now.
    /// </summary>
    /// <param name="rules">The world's rules.</param>
    /// <param name="population">How many sabpoles there are.</param>
    /// <param name="gained">How many more were born than died since this was last called.</param>
    /// <param name="isFounding">
    /// Whether founders are still coming. Nothing builds up while they are: a world can wait a long time to take off for want of other things
    /// than energy, and would boom when it did if there were far too much by then.
    /// </param>
    /// <param name="seconds">How long ago it was last called.</param>
    internal void Update(WorldRules rules, int population, int gained, bool isFounding, float seconds)
    {
        var sabpoles = float.Max(1, population);

        // Kept up to date even when it isn't used, so that it's right if balancing gets turned on.
        Growth += ((gained / sabpoles / seconds) - Growth) * float.Min(1, seconds / rules.BalancingSmoothing);

        if (rules.BalancingStrength <= 0)
        {
            Plenty = 1;
            return;
        }

        var shortfall = Shortfall(rules, sabpoles * float.Exp(Growth * rules.BalancingLookAhead));

        if (rules.BalancingBuildUpTime <= 0)
        {
            Standing = 1;
        }
        else if (!isFounding)
        {
            Standing = Limited(rules, Standing * float.Pow(shortfall, seconds / rules.BalancingBuildUpTime));
        }

        Plenty = Limited(rules, Standing * float.Pow(shortfall, rules.BalancingStrength));
    }

    /// <summary>
    /// How many times more sabpoles it would take to be in range when the population is heading for this many: more than 1 for too
    /// few, less for too many, and 1 in range. So there's no jolt on leaving it.
    /// </summary>
    private static float Shortfall(WorldRules rules, float heading)
    {
        var nearest = heading > rules.BalancingMostPopulation ? rules.BalancingMostPopulation
            : heading < rules.BalancingLeastPopulation ? rules.BalancingLeastPopulation
            : heading;

        return Limited(rules, nearest / heading);
    }

    private static float Limited(WorldRules rules, float plenty) => float.Clamp(plenty, 1 / rules.BalancingLimit, rules.BalancingLimit);

    internal BalancingFile ToFile() => new(Growth, Plenty, Standing);

    internal void Restore(BalancingFile file) => (Growth, Plenty, Standing) = (file.Growth, file.Plenty, file.Standing);
}
