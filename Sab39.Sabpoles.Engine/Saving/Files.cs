using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Engine.Saving;

// What's in each JSON file of a saved world: see Docs/WIP/save-format.md. Dictionaries are ordered
// wherever the engine goes through the things in them in order, since that decides which random
// number each gets.

/// <remarks>
/// Everything but the format can be left out, so that what a new world starts from (see
/// <see cref="Genesis"/>) only has to say what's different about it: the rules it changes, usually.
/// </remarks>
internal sealed record WorldFile(
    int Format,
    int? Seed = null,
    RandomFile? Random = null,
    int Ticks = 0,
    long Millis = 0,
    float[]? Size = null,
    OrderedDictionary<string, float>? Rules = null,
    long Born = 0,
    FoundingFile? Founding = null,
    DueFile? Due = null,
    float[]? Nourishment = null,
    PlantFile[]? Plants = null,
    string[]? Sabpoles = null,
    string[][]? Touching = null,
    BalancingFile? Balancing = null);

internal sealed record RandomFile(string Algorithm, int[] State);

internal sealed record FoundingFile(bool IsDropping, bool IsFounding, float SinceBatch, float UntilDrop);

internal sealed record DueFile(float PlantStep, float Seedlings);

/// <param name="Growth">See <see cref="Balancing.Growth"/>.</param>
/// <param name="Plenty">See <see cref="Balancing.Plenty"/>.</param>
/// <param name="Standing">See <see cref="Balancing.Standing"/>.</param>
/// <param name="HasBoomed">See <see cref="Balancing.HasBoomed"/>. True for a world from before balancing waited for that, so that it carries on.</param>
internal sealed record BalancingFile(float Growth, float Plenty, float Standing = 1, bool HasBoomed = true);

internal sealed record PlantFile(float[] Position, float Radius, float Freshness, bool IsGrowing, float AreaAfterGrowing);

/// <summary>
/// What a sabpole was born as.
/// </summary>
/// <param name="Format">See <see cref="Files.Format"/>.</param>
/// <param name="Generation">See <see cref="Evolution.Genome.Generation"/>.</param>
/// <param name="HueShift">See <see cref="Evolution.Phenotype.HueShift"/>.</param>
/// <param name="Mutations">The IDs of its mutations, which are in a <see cref="MutationsFile"/>.</param>
/// <param name="Genes">Its genes, by organ and then by name.</param>
/// <param name="DormantGenes">See <see cref="Evolution.Genome.DormantGenes"/>.</param>
internal sealed record GenomeFile(
    int Format,
    int Generation,
    float HueShift,
    string[] Mutations,
    OrderedDictionary<string, OrderedDictionary<string, GeneFile>> Genes,
    DormantGeneFile[]? DormantGenes = null);

/// <param name="Value">Its value.</param>
/// <param name="Dimorphism">Its dimorphism, or null if that's <see cref="UsualDimorphism"/>.</param>
internal sealed record GeneFile(float Value, float? Dimorphism = null)
{
    public const float UsualDimorphism = 0.5f;
}

internal sealed record DormantGeneFile(string Organ, string OrganType, string Name, GeneFile Gene, string[] AddedBy);

/// <summary>
/// Mutations, for the sabpoles that have them to refer to by ID. Not one of <see cref="FilesContext"/>'s: see <see cref="MutationTypes.SerializerOptions"/>.
/// </summary>
/// <param name="Format">See <see cref="Files.Format"/>.</param>
/// <param name="Mutations">The mutations.</param>
/// <param name="Types">The identifiers of the types of mutation that can happen in the world, in the order they get their chances.</param>
internal sealed record MutationsFile(int Format, IMutation[] Mutations, string[]? Types = null);

internal sealed record StateFile(
    int Format,
    float[] Position,
    float Rotation,
    float[] Velocity,
    float AngularVelocity,
    float Age,
    float SpentPerArea,
    float Radius,
    float Energy,
    float FoodOverlap,
    CooldownsFile Cooldowns,
    float MatingFeeling,
    BrainFile Brain,
    HistoryFile History,
    PregnancyFile? Pregnancy = null,
    SensesFile? Senses = null);

internal sealed record CooldownsFile(float Fathering, float Mothering);

/// <param name="Bump">What <see cref="Evolution.Reproduction.BumpReceptor"/> reads.</param>
/// <param name="Advance">What <see cref="Evolution.Reproduction.AdvanceReceptor"/> reads.</param>
/// <param name="Eating">What <see cref="Evolution.Eating.EatingReceptor"/> reads.</param>
/// <param name="ReachingFood">How much it still feels getting to where it could eat.</param>
/// <param name="Birth">How much it still feels giving birth.</param>
internal sealed record SensesFile(float Bump = 0, float Advance = 0, float Eating = 0, float ReachingFood = 0, float Birth = 0);

internal sealed record PregnancyFile(float Elapsed, float Distance, float Grown, GenomeFile Child);

internal sealed record BrainFile(
    float ThinkingDue,
    OrderedDictionary<string, NeuronStateFile> Neurons,
    OrderedDictionary<string, ConnectionStateFile> Connections,
    float? SatisfactionAverage = null);

internal sealed record NeuronStateFile(float Output, float? Average = null);

/// <param name="Weight">What it is now.</param>
/// <param name="Nudge">What's being tried out on top of that.</param>
/// <param name="Learned">How far learning has moved it since birth.</param>
/// <param name="LastNoise">Only in files from before what's tried out faded, and not used.</param>
internal sealed record ConnectionStateFile(float Weight, float Nudge = 0, float Learned = 0, float? LastNoise = null);

internal sealed record HistoryFile(float StartingEnergy, float Eaten, OrderedDictionary<string, float> Spent, int Mothered = 0, int Fathered = 0);

/// <summary>
/// The history of the whole population: see <see cref="PopulationHistory"/>.
/// </summary>
internal sealed record PopulationFile(
    int Format,
    long Interval,
    long NextSample,
    long NextStock,
    int MostSabpoles,
    OrderedDictionary<string, int> Peaks,
    long[] Ages,
    OrderedDictionary<string, double> Totals,
    OrderedDictionary<string, double> SpentByDead,
    SampleFile[] Samples);

/// <param name="Seconds">When it was.</param>
/// <param name="Spreads">For each, the lowest there was, then how many there were of that and each after it.</param>
/// <param name="Totals">What's been added up by then.</param>
/// <param name="Spent">How much energy had been spent on each thing by then.</param>
/// <param name="Levels">What the whole world had.</param>
internal sealed record SampleFile(
    float Seconds,
    OrderedDictionary<string, int[]> Spreads,
    OrderedDictionary<string, double> Totals,
    OrderedDictionary<string, double> Spent,
    OrderedDictionary<string, float> Levels);

/// <summary>
/// How the files are read and written.
/// </summary>
/// <remarks>
/// Strict about what it reads: a property that's missing, or that nothing here knows, is an error
/// rather than being quietly lost.
/// </remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(WorldFile))]
[JsonSerializable(typeof(GenomeFile))]
[JsonSerializable(typeof(StateFile))]
internal sealed partial class FilesContext : JsonSerializerContext;

/// <summary>
/// The same, for the history, which is mostly long lists of numbers that would each get a line to themselves if it were
/// laid out to be read.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(PopulationFile))]
internal sealed partial class HistoryContext : JsonSerializerContext;

internal static class Files
{
    /// <summary>
    /// The version every kind of file is at.
    /// </summary>
    public const int Format = 10;

    /// <summary>
    /// The oldest version that a world's settings can be read from. Nothing about a world's sabpoles can be from before <see cref="Format"/>.
    /// </summary>
    public const int OldestSettingsFormat = 9;

    /// <summary>
    /// A name from the code as it is in a file.
    /// </summary>
    public static string Name(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    public static float[] FromVector(Vector2 vector) => [vector.X, vector.Y];

    public static Vector2 ToVector(float[] numbers)
        => numbers is [var x, var y] ? new(x, y) : throw new InvalidDataException("A place or velocity has to be two numbers.");

    /// <param name="format">The version it's at.</param>
    /// <param name="oldest">The oldest that will do.</param>
    public static void CheckFormat(int format, int oldest = Format)
    {
        if (format < oldest || format > Format) throw new InvalidDataException($"It's in format {format}, and this version can only read format {Format}.");
    }
}
