using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Claws;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Something each sabpole has its own amount of, counted in steps: how many sabpoles there are at each.
/// </summary>
/// <remarks>
/// Besides those here, there's one for everything that any type of organ has to measure, so it doesn't take anything more to have one for a new kind of organ.
/// </remarks>
public sealed class Spread
{
    // First, so that it's there by the time any of the rest are made.
    private static readonly List<Spread> all = [];

    private Spread(string name, Func<Sabpole, int?> getStep)
    {
        Name = name;
        GetStep = getStep;
        Index = all.Count;
        all.Add(this);
    }

    public static Spread Generation { get; } = new("generation", sabpole => sabpole.Phenotype.Generation);

    /// <summary>
    /// On the scale of <see cref="AgeScale"/>.
    /// </summary>
    public static Spread Age { get; } = new("age", sabpole => AgeScale.StepAt(sabpole.Age));

    /// <summary>
    /// How full of energy, in steps of <see cref="Sample.EnergyStep"/>.
    /// </summary>
    public static Spread Energy { get; } = new("energy", sabpole => Sample.StepOf(sabpole.EnergyFraction));

    /// <summary>
    /// How healthy, in the same steps.
    /// </summary>
    public static Spread Health { get; } = new("health", sabpole => Sample.StepOf(sabpole.Health));

    /// <summary>
    /// In steps of <see cref="HueStep"/>.
    /// </summary>
    public static Spread Hue { get; } = new("hue", sabpole => int.Min((int)(sabpole.Hue / HueStep), HueSteps - 1));

    /// <summary>
    /// How many degrees each step of <see cref="Hue"/> is.
    /// </summary>
    public const int HueStep = 10;

    public const int HueSteps = 360 / HueStep;

    /// <summary>
    /// The radius it grows to, in tenths.
    /// </summary>
    public static Spread BodySize { get; } = new("bodySize", sabpole => Tenths(sabpole.Body.AdultRadius.Value));

    /// <summary>
    /// How long the one it's carrying should take, in seconds. Only those that are pregnant.
    /// </summary>
    public static Spread PregnancyLength { get; } = new("pregnancyLength", sabpole => (int?)sabpole.Body.Pregnancy?.Duration);

    /// <summary>
    /// How much of how far its weights have moved since birth is from really having learned something, in twentieths: see <see cref="Brain.Progress"/>.
    /// </summary>
    public static Spread LearnedShare { get; } = new("learnedShare", sabpole =>
    {
        var (learned, notLearned, _) = sabpole.Brain.Progress ?? default;
        return learned + notLearned > 0 ? Sample.StepOf(learned / (learned + notLearned)) : null;
    });

    private static readonly Dictionary<OrganMeasure, Spread> ofMeasures = OrganMeasure.All.Index().ToDictionary(each => each.Item, each => new Spread(each.Item.Name, sabpole =>
        sabpole.Measures[each.Index] is not { } value ? null : each.Item.IsWhole ? (int)value : Tenths(value)));

    /// <summary>
    /// The one for something about organs.
    /// </summary>
    public static Spread Of(OrganMeasure measure) => ofMeasures[measure];

    // Those that something here goes by in particular.
    public static Spread FinSize => Of(FinsOrgan.Size);
    public static Spread TailLength => Of(TailOrgan.Size);
    public static Spread StomachSize => Of(StomachOrgan.SizeMeasure);
    public static Spread Eyes => Of(EyeOrgan.Count);
    public static Spread Claws => Of(ClawOrgan.Count);
    public static Spread Neurons => Of(NeuronBase.Count);
    public static Spread ConnectedNeurons => Of(NeuronBase.ConnectedCount);
    public static Spread Connections => Of(ConnectionOrgan.Count);

    /// <summary>
    /// How many connected neurons it takes for there to be anything much to a brain.
    /// </summary>
    private const int LeastBrain = 3;

    /// <summary>
    /// Whether a sabpole can swim, turn and think: it has fins, a tail and at least three neurons that are connected: see <see cref="NeuronBase.IsConnected"/>.
    /// </summary>
    internal static bool HasFinsTailAndBrain(Sabpole sabpole)
        => FinSize.GetStep(sabpole) is not null && TailLength.GetStep(sabpole) is not null && ConnectedNeurons.GetStep(sabpole) >= LeastBrain;

    /// <summary>
    /// Whether it has all that and an eye as well.
    /// </summary>
    internal static bool HasEverything(Sabpole sabpole) => HasFinsTailAndBrain(sabpole) && Eyes.GetStep(sabpole) is not null;

    internal static bool HasClaws(Sabpole sabpole) => Claws.GetStep(sabpole) is not null;

    /// <summary>
    /// Every one there is.
    /// </summary>
    public static ImmutableArray<Spread> All { get; } = [.. all];

    /// <summary>
    /// What it's called in a saved world.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Which step a sabpole is at, or null for one that doesn't count.
    /// </summary>
    public Func<Sabpole, int?> GetStep { get; }

    /// <summary>
    /// Where it is in <see cref="All"/>.
    /// </summary>
    internal int Index { get; }

    /// <summary>
    /// How many whole tenths there are in a number, allowing for one that's meant to be exact not quite being.
    /// </summary>
    private static int Tenths(float value) => (int)((value * 10) + 0.001f);
}
