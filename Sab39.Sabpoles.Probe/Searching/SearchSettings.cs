using System.Text.Json;
using System.Text.Json.Serialization;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// What a search is looking for and what it's allowed to change: Utils/search.json, and a copy of it in each batch.
/// </summary>
internal sealed record SearchSettings
{
    /// <summary>
    /// What every world starts from, before any changes: one of <see cref="Genesis.Names"/>, or a saved world's file.
    /// </summary>
    public string Genesis { get; init; } = Engine.Genesis.Default;

    public Goals Goals { get; init; } = new();

    /// <summary>
    /// The rules that can't be changed.
    /// </summary>
    public string[] Locked { get; init; } = [];

    /// <summary>
    /// The least and most that some rules can be changed to, where that's less than they could be. Null for no limit.
    /// </summary>
    public Dictionary<string, float?[]> Limits { get; init; } = [];

    /// <summary>
    /// How often a world is saved, in simulated minutes, besides whenever it gets through a stage.
    /// </summary>
    public float SaveEveryMinutes { get; init; } = 30;

    /// <summary>
    /// How slow a world can get before it's given up on, as how many real seconds a simulated one takes. It's only there to catch
    /// settings that all but hang, since how slow a world is depends on what else is running.
    /// </summary>
    public float SlowestTimesRealTime { get; init; } = 5;

    /// <summary>
    /// How big the changes are to something picked at random: the standard deviation of the log of what it's multiplied by.
    /// </summary>
    public float RandomSpread { get; init; } = 0.5f;

    /// <summary>
    /// The same for variations on settings that did well.
    /// </summary>
    public float VariationSpread { get; init; } = 0.25f;

    /// <summary>
    /// How many hours each world has to last with one of a finalist's changes put back, to say it didn't need that change, and how
    /// many worlds that's tried in.
    /// </summary>
    public Stage PutBack { get; init; } = new(2, 2);

    public SabpolesSession Create(int seed, IReadOnlyDictionary<string, float> rules)
    {
        if (!File.Exists(Genesis)) return SabpolesSession.Create(seed, Genesis, rules);

        using var file = File.OpenRead(Genesis);
        return SabpolesSession.Load(file, seed, rules);
    }

    /// <summary>
    /// The least and most that a rule can be here.
    /// </summary>
    public (float Least, float Most) LimitsOf(RuleDescriptor rule)
        => Limits.GetValueOrDefault(rule.FileName) is [var least, var most]
            ? (float.Max(rule.Min, least ?? float.NegativeInfinity), float.Min(rule.Max, most ?? float.PositiveInfinity))
            : (rule.Min, rule.Max);

    public bool CanChange(RuleDescriptor rule) => !Locked.Contains(rule.FileName);

    /// <summary>
    /// Whether these changes are all ones that can be made here.
    /// </summary>
    public bool Allows(IReadOnlyDictionary<string, float> changes)
        => changes.All(change => Settings.Named(change.Key) is { } rule
            && CanChange(rule)
            && rule.IsValid(change.Value)
            && LimitsOf(rule) is var (least, most)
            && change.Value >= least
            && change.Value <= most);

    /// <exception cref="InvalidDataException">Something in it doesn't make sense.</exception>
    public void Check()
    {
        foreach (var name in Locked.Concat(Limits.Keys))
        {
            if (Settings.Named(name) is null) throw new InvalidDataException($"There's no setting called {name}. They're named as in a saved world, such as noFoundingPopulation.");
        }

        if (Limits.FirstOrDefault(limit => limit.Value.Length != 2) is { Key: { } wrong }) throw new InvalidDataException($"The limits of {wrong} should be [least, most].");
        if (Goals.Stages.Length == 0) throw new InvalidDataException("There have to be some stages.");
    }
}

/// <summary>
/// Reading and writing what a search keeps on disk.
/// </summary>
internal static class SearchFiles
{
    private static readonly JsonSerializerOptions options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, options);

    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, options) ?? throw new InvalidDataException("There's nothing in it.");

    public static T ReadFile<T>(string path) => Read<T>(File.ReadAllText(path));

    /// <summary>
    /// Writes a file beside where it's going and then moves it there, so that being cut short never leaves half of one.
    /// </summary>
    public static void WriteSafely(string path, Action<Stream> write)
    {
        var part = $"{path}.part";
        using (var stream = File.Create(part))
        {
            write(stream);
        }

        File.Move(part, path, overwrite: true);
    }

    public static void WriteSafely(string path, string text)
        => WriteSafely(path, stream =>
        {
            using StreamWriter writer = new(stream);
            writer.Write(text);
        });
}
