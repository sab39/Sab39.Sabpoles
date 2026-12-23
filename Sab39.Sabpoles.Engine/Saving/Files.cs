using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Sab39.Sabpoles.Engine.Saving;

// What's in each JSON file of a saved world: see Docs/WIP/save-format.md. Dictionaries are ordered
// wherever the engine goes through the things in them in order, since that decides which random
// number each gets.

internal sealed record WorldFile(
    int Format,
    int Seed,
    RandomFile Random,
    int Ticks,
    long Millis,
    float[] Size,
    OrderedDictionary<string, float> Rules,
    long Born,
    FoundingFile Founding,
    DueFile Due,
    float[] Nourishment,
    PlantFile[] Plants,
    string[] Sabpoles,
    string[][] Touching);

internal sealed record RandomFile(string Algorithm, int[] State);

internal sealed record FoundingFile(bool IsDropping, bool IsFounding, float SinceDrop, float SinceBatch);

internal sealed record DueFile(float PlantStep, float Seedlings);

internal sealed record PlantFile(float[] Position, float Radius, float Freshness, bool IsGrowing, float AreaAfterGrowing);

internal sealed record GenomeFile(
    int Format,
    int Generation,
    OrderedDictionary<string, GeneValue> Genes,
    OrderedDictionary<string, EyeFile> Eyes,
    OrderedDictionary<string, NeuronFile> Neurons,
    OrderedDictionary<string, ConnectionFile> Connections);

internal sealed record GeneValue(float Value, float Dimorphism);

internal sealed record EyeFile(GeneValue Direction, GeneValue FieldOfView, GeneValue Range, RodsFile Rods, OrderedDictionary<string, ConeFile> Cones);

internal sealed record RodsFile(GeneValue Strength);

internal sealed record ConeFile(GeneValue Strength, GeneValue Hue, GeneValue HueWidth);

internal sealed record NeuronFile();

internal sealed record ConnectionFile(float Weight, float Plasticity);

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
    public const int Format = 1;

    /// <summary>
    /// A name from the code as it is in a file.
    /// </summary>
    public static string Name(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    public static float[] FromVector(Vector2 vector) => [vector.X, vector.Y];

    public static Vector2 ToVector(float[] numbers)
        => numbers is [var x, var y] ? new(x, y) : throw new InvalidDataException("A place or velocity has to be two numbers.");

    public static void CheckFormat(int format)
    {
        if (format != Format) throw new InvalidDataException($"It's in format {format}, and this version only knows format {Format}.");
    }

    /// <summary>
    /// Makes sure nothing was lost in turning a file into what the engine has, given what saving that
    /// again would come to.
    /// </summary>
    /// <remarks>
    /// The files can describe brains that the engine can't have yet, so this is what refuses them.
    /// </remarks>
    public static void CheckNothingLost<T>(T file, T savedAgain, JsonTypeInfo<T> type)
    {
        if (JsonNode.DeepEquals(JsonSerializer.SerializeToNode(file, type), JsonSerializer.SerializeToNode(savedAgain, type))) return;

        throw new InvalidDataException("It has something in it that this version can't do, such as a brain wired differently from today's.");
    }
}
