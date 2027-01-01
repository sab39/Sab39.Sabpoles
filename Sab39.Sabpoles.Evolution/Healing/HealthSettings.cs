using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Healing;

/// <summary>
/// How sabpoles heal, and how being hurt feels.
/// </summary>
[Settings]
public sealed class HealthSettings
{
    /// <summary>
    /// How long it would take to heal from nearly dead to perfect health, in seconds, for a sabpole that wasn't spending any energy on anything else.
    /// </summary>
    [Rule("Health", Min = 0.1f)]
    public float HealingTime { get; set; } = 200;

    /// <summary>
    /// How much energy a sabpole has to be spending on everything else to halve how fast it heals, a second and per unit of body area. Twice as much leaves it a third as fast.
    /// </summary>
    /// <remarks>
    /// They usually spend about half this, so they heal half as fast again while they're asleep.
    /// </remarks>
    [Rule("Health", Min = 0.0001f)]
    public float HealingHalvingExertion { get; set; } = 0.009f;

    /// <summary>
    /// How full of energy a sabpole has to be to heal while it's awake, as a fraction.
    /// </summary>
    [Rule("Health", Max = 1)]
    public float HealingEnergy { get; set; } = 0.4f;

    /// <summary>
    /// How much energy healing all the way would cost, per unit of body area. It's no dearer for being unhealthy, unlike everything else.
    /// </summary>
    /// <remarks>
    /// It doesn't age a sabpole either, so it can always recover as much health as its age allows.
    /// </remarks>
    [Rule("Health")]
    public float HealingCostPerArea { get; set; } = 0.5f;

    /// <summary>
    /// How bad being hurt feels at the time, fading afterwards, for losing at least <see cref="WorstHurt"/>.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float HurtDissatisfaction { get; set; } = 1;

    /// <summary>
    /// How much health there is to lose at once for it to feel as bad as that can, as a fraction of the most it could have at its age. Losing less
    /// feels proportionally less bad.
    /// </summary>
    [Rule("Satisfaction", Min = 0.01f, Max = 1)]
    public float WorstHurt { get; set; } = 0.2f;

    /// <summary>
    /// How good healing as fast as it can feels.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float HealingSatisfaction { get; set; } = 0.1f;

    /// <summary>
    /// How bad not being as healthy as it could be at its age feels: this much when it's nearly dead, and proportionally less for less than that.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float InjuredDissatisfaction { get; set; } = 0.3f;

    /// <summary>
    /// How badly hurt a sabpole has to be for it to be something it never gets used to, as a fraction of the health it could have at its age.
    /// </summary>
    [Rule("Satisfaction", Max = 0.99f)]
    public float AgonizingInjury { get; set; } = 0.5f;

    /// <summary>
    /// How much worse than usual things always feel when it's nearly dead, however long that lasts. Nothing at <see cref="AgonizingInjury"/>.
    /// </summary>
    /// <remarks>
    /// Everything else only feels as bad as it is compared with usual: see <see cref="Brains.Brain.Learn"/>. This is on top of <see cref="SabpoleBody.Satisfaction"/>.
    /// </remarks>
    [Rule("Satisfaction", Max = 1)]
    public float AgonyDissatisfaction { get; set; } = 0.3f;
}