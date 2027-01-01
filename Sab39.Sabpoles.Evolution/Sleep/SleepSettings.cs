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
    /// <remarks>
    /// Nearly full, because it never gets any fuller than this while it's awake, and the fuller it is, the readier it is to mate and the longer it stays awake.
    /// </remarks>
    [Rule("Sleep", Max = 1)]
    public float WakingEnergy { get; set; } = 0.95f;

    /// <summary>
    /// How much of what its body usually costs just to have it costs while it's asleep, as a fraction, its brain and everything else included.
    /// </summary>
    [Rule("Sleep", Max = 1)]
    public float SleepingUpkeep { get; set; } = 0.1f;

    /// <summary>
    /// How many times as fast it digests while it's asleep.
    /// </summary>
    /// <remarks>
    /// So that it doesn't have to spend most of its life asleep, even though it can't keep up with what it spends while it's awake.
    /// </remarks>
    [Rule("Sleep", Min = 1)]
    public float SleepingDigestion { get; set; } = 8;

    /// <summary>
    /// The most of the energy it gets from its stomach that it can spend on healing while it's asleep, as a fraction, so that it always has more by the time it wakes.
    /// </summary>
    /// <remarks>
    /// It heals however little energy it has then, unlike when it's awake: see <see cref="HealthSettings.HealingEnergy"/>.
    /// </remarks>
    [Rule("Sleep", Max = 1)]
    public float SleepingHealingShare { get; set; } = 0.75f;
}
