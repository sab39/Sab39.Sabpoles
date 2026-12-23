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
    string[][]? Touching = null);

internal sealed record RandomFile(string Algorithm, int[] State);

/// <param name="SinceDrop">Only in older files, and ignored.</param>
internal sealed record FoundingFile(bool IsDropping, bool IsFounding, float SinceBatch, float UntilDrop = 0, float? SinceDrop = null);

internal sealed record DueFile(float PlantStep, float Seedlings);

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

internal sealed record ConeFile(GeneValue Strength, GeneValue Hue, GeneValue HueWidth);

internal sealed record NeuronFile();

internal sealed record ConnectionFile(NumberOrRange Weight, NumberOrRange Plasticity);

internal sealed record StateFile(
    int Format,
    float[] Position,
    float Rotation,
    float[] Velocity,
    float AngularVelocity,
    float Age,
    float Radius,
    float Energy,
    float FoodOverlap,
    CooldownsFile Cooldowns,
    BrainFile Brain,
    HistoryFile History,
    PregnancyFile? Pregnancy = null);

internal sealed record CooldownsFile(float Fathering, float Mothering);

internal sealed record PregnancyFile(float FetusRadius, float Cost, GenomeFile Child);

internal sealed record BrainFile(
    float ThinkingDue,
    float SatisfactionAverage,
    OrderedDictionary<string, NeuronStateFile> Neurons,
    OrderedDictionary<string, ConnectionStateFile> Connections);

internal sealed record NeuronStateFile(float Output);

internal sealed record ConnectionStateFile(float Weight, float LastNoise);

internal sealed record HistoryFile(float StartingEnergy, float Eaten, OrderedDictionary<string, float> Spent);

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

internal static class Files
{
    /// <summary>
    /// The version every kind of file is at.
    /// </summary>
    /// <remarks>
    /// Format 1 is still read. It had a connection from <c>fix</c> to every neuron, inputs included,
    /// with a plasticity of zero, and every connection that could exist, most of them near zero.
    /// </remarks>
    public const int Format = 2;

    /// <summary>
    /// A name from the code as it is in a file.
    /// </summary>
    public static string Name(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    public static float[] FromVector(Vector2 vector) => [vector.X, vector.Y];

    public static Vector2 ToVector(float[] numbers)
        => numbers is [var x, var y] ? new(x, y) : throw new InvalidDataException("A place or velocity has to be two numbers.");

    public static void CheckFormat(int format)
    {
        if (format is < 1 or > Format) throw new InvalidDataException($"It's in format {format}, and this version only knows up to format {Format}.");
    }
}
