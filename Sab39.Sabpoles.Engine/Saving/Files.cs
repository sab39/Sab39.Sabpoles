using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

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

internal sealed record GenomeFile(
    int Format,
    int Generation,
    OrderedDictionary<string, GeneValue> Genes,
    OrderedDictionary<string, EyeFile> Eyes,
    OrderedDictionary<string, NeuronFile> Neurons,
    OrderedDictionary<string, ConnectionFile> Connections);

internal sealed record GeneValue(NumberOrRange Value, NumberOrRange Dimorphism);

/// <summary>
/// A number in a genome, or in what a founder is, the least and most of a range to pick one from.
/// </summary>
[JsonConverter(typeof(NumberOrRangeConverter))]
internal readonly record struct NumberOrRange(float Min, float Max)
{
    public bool IsRange => Min != Max;

    public static implicit operator NumberOrRange(float number) => new(number, number);
}

/// <summary>
/// Writes one as just a number, or as a pair for a range.
/// </summary>
internal sealed class NumberOrRangeConverter : JsonConverter<NumberOrRange>
{
    public override NumberOrRange Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.Number) return reader.GetSingle();

        if (reader.TokenType is JsonTokenType.StartArray
            && reader.Read() && reader.TokenType is JsonTokenType.Number && reader.GetSingle() is var min
            && reader.Read() && reader.TokenType is JsonTokenType.Number && reader.GetSingle() is var max
            && reader.Read() && reader.TokenType is JsonTokenType.EndArray)
        {
            return new(min, max);
        }

        throw new JsonException("It has to be a number, or the least and most of a range.");
    }

    public override void Write(Utf8JsonWriter writer, NumberOrRange value, JsonSerializerOptions options)
    {
        if (!value.IsRange)
        {
            writer.WriteNumberValue(value.Min);
            return;
        }

        writer.WriteStartArray();
        writer.WriteNumberValue(value.Min);
        writer.WriteNumberValue(value.Max);
        writer.WriteEndArray();
    }
}

internal sealed record EyeFile(GeneValue Direction, GeneValue FieldOfView, GeneValue Range, RodsFile Rods, OrderedDictionary<string, ConeFile> Cones);

internal sealed record RodsFile(GeneValue Strength);

internal sealed record ConeFile(GeneValue Strength, GeneValue Hue, GeneValue HueWidth, GeneValue HueRelativity);

internal sealed record NeuronFile();

internal sealed record ConnectionFile(NumberOrRange Weight, NumberOrRange Plasticity);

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

/// <param name="Bump">What <see cref="Brains.Inputs.Bump"/> reads.</param>
/// <param name="Advance">What <see cref="Brains.Inputs.Advance"/> reads.</param>
/// <param name="Eating">What <see cref="Brains.Inputs.Eating"/> reads.</param>
/// <param name="ReachingFood">How much it still feels getting to where it could eat.</param>
/// <param name="Birth">How much it still feels giving birth.</param>
internal sealed record SensesFile(float Bump = 0, float Advance = 0, float Eating = 0, float ReachingFood = 0, float Birth = 0);

internal sealed record PregnancyFile(float Elapsed, float Distance, GenomeFile Child, float? Grown = null);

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
    /// The version every kind of file is at, and the only one that can be read.
    /// </summary>
    public const int Format = 9;

    /// <summary>
    /// A name from the code as it is in a file.
    /// </summary>
    public static string Name(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    public static float[] FromVector(Vector2 vector) => [vector.X, vector.Y];

    public static Vector2 ToVector(float[] numbers)
        => numbers is [var x, var y] ? new(x, y) : throw new InvalidDataException("A place or velocity has to be two numbers.");

    public static void CheckFormat(int format)
    {
        if (format != Format) throw new InvalidDataException($"It's in format {format}, and this version can only read format {Format}.");
    }
}
