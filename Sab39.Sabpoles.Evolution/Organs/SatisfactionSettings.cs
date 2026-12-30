using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What feels good and bad: see <see cref="SabpoleBody.Satisfaction"/>. What's felt adds up, to no more than 1 either way.
/// </summary>
[Settings]
public sealed class SatisfactionSettings
{
    /// <summary>
    /// How good eating as fast as it can feels. Eating more slowly feels proportionally less good.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float EatingSatisfaction { get; set; } = 0.3f;

    /// <summary>
    /// How good it feels to get to where there's something it could eat, from where there wasn't, fading
    /// afterwards. It doesn't matter whether it eats: it might be too full, or not willing to.
    /// </summary>
    /// <remarks>
    /// Only getting there, because if being there felt good, leaving would feel bad next to that.
    /// </remarks>
    [Rule("Satisfaction", Max = 1)]
    public float ReachingFoodSatisfaction { get; set; } = 0.2f;

    /// <summary>
    /// How bad starving feels: this much with no energy left, and nothing at <see cref="StarvingBelow"/>.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float StarvingDissatisfaction { get; set; } = 0.6f;

    /// <summary>
    /// How full of energy a sabpole has to be not to feel as if it's starving, as a fraction.
    /// </summary>
    [Rule("Satisfaction", Min = 0.01f, Max = 1)]
    public float StarvingBelow { get; set; } = 0.25f;

    /// <summary>
    /// How good mating that works feels, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float MatingSatisfaction { get; set; } = 1;

    /// <summary>
    /// How bad trying to mate feels when nothing comes of it, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float FailedMatingDissatisfaction { get; set; } = 0.1f;

    /// <summary>
    /// How good giving birth feels, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float BirthSatisfaction { get; set; } = 1;

    /// <summary>
    /// How good it feels to have a child growing at full speed inside. One growing more slowly
    /// feels proportionally less good.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float PregnancySatisfaction { get; set; } = 0.2f;

    /// <summary>
    /// How bad it feels when a child isn't growing at all because there isn't the energy for it. One
    /// that's only slowed down feels proportionally less bad.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float StalledPregnancyDissatisfaction { get; set; } = 0.3f;
}
