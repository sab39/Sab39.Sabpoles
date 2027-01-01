using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Sleep;

/// <summary>
/// When sabpoles with food in their stomachs fall asleep, and what that saves them.
/// </summary>
[Settings]
public sealed class SleepSettings
{
    /// <summary>
    /// How little energy a sabpole has to have to fall asleep, as a fraction of what it can hold, if there's anything in its stomach.
    /// </summary>
    [Rule("Sleep", Max = 1)]
    public float SleepingEnergy { get; set; } = 0.2f;

    /// <summary>
    /// How full of energy it has to be to wake up again. It wakes before that if its stomach empties.
    /// </summary>
    [Rule("Sleep", Max = 1)]
    public float WakingEnergy { get; set; } = 0.5f;

    /// <summary>
    /// How much of what its body usually costs just to have it costs while it's asleep, as a fraction, its brain and everything else included.
    /// </summary>
    [Rule("Sleep", Max = 1)]
    public float SleepingUpkeep { get; set; } = 0.1f;

    /// <summary>
    /// The most of the energy it gets from its stomach that it can spend on healing while it's asleep, as a fraction, so that it always has more by the time it wakes.
    /// </summary>
    /// <remarks>
    /// It heals however little energy it has then, unlike when it's awake: see <see cref="HealthSettings.HealingEnergy"/>.
    /// </remarks>
    [Rule("Sleep", Max = 1)]
    public float SleepingHealingShare { get; set; } = 0.75f;
}
