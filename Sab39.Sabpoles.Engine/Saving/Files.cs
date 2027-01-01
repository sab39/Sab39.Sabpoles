using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Universe;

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
    BalancingFile? Balancing = null,
    CurrentsFile? Currents = null,
    float[]? LatelyFromLiving = null,
    float[]? LatelyFromDying = null,
    CorpseFile[]? Corpses = null);

internal sealed record RandomFile(string Algorithm, int[] State);

/// <param name="IsFounding">See <see cref="SabpolesSpace.IsFounding"/>.</param>
/// <param name="SinceBatch">How long since the last founders came, in seconds, slowed as they are.</param>
/// <param name="UntilDrop">How long until nourishment next drops, in seconds, if there weren't any plants.</param>
/// <param name="IsDropping">Only in a world from when nourishment could stop dropping, and ignored.</param>
internal sealed record FoundingFile(bool IsFounding, float SinceBatch, float UntilDrop, bool? IsDropping = null);

internal sealed record DueFile(float PlantStep, float Seedlings);

/// <param name="Growth">See <see cref="Balancing.Growth"/>.</param>
/// <param name="Plenty">See <see cref="Balancing.Plenty"/>.</param>
/// <param name="Standing">See <see cref="Balancing.Standing"/>.</param>
/// <param name="HasBoomed">See <see cref="Balancing.HasBoomed"/>. True for a world from before balancing waited for that, so that it carries on.</param>
/// <param name="Uncounted">How many more have been born than died since the population was last balanced.</param>
internal sealed record BalancingFile(float Growth, float Plenty, float Standing = 1, bool HasBoomed = true, int Uncounted = 0)
{
    public static BalancingFile From(Balancing balancing, int uncounted) => new(balancing.Growth, balancing.Plenty, balancing.Standing, balancing.HasBoomed, uncounted);
}

/// <param name="Second">When the currents were last worked out: see <see cref="Universe.Currents.State"/>.</param>
/// <param name="SteadyCover">How much of the ground upstream of each grid square was thicket then, the way the steady part flows.</param>
/// <param name="VaryingCover">The same, the way the varying part flowed.</param>
/// <param name="Eddies">The eddies there are.</param>
internal sealed record CurrentsFile(long Second, float[] SteadyCover, float[] VaryingCover, EddyFile[] Eddies)
{
    public static CurrentsFile From(Currents currents)
        => new(currents.State.Second, [.. currents.State.SteadyCover], [.. currents.State.VaryingCover], [.. currents.Eddies.All.Select(EddyFile.From)]);
}

/// <summary>
/// An <see cref="Eddy"/>.
/// </summary>
internal sealed record EddyFile(float[] Centre, float Radius, bool IsClockwise, float Start, float Sweep, bool IsWhole, float Vigour, long Began, float Life)
{
    public static EddyFile From(Eddy eddy)
        => new(Files.FromVector(eddy.Centre), eddy.Radius, eddy.IsClockwise, eddy.Start, eddy.Sweep, eddy.IsWhole, eddy.Vigour, eddy.Began, eddy.Life);

    public Eddy ToEddy() => new(Files.ToVector(Centre), Radius, IsClockwise, Start, Sweep, IsWhole, Vigour, Began, Life);
}

/// <param name="Position">Where its middle is.</param>
/// <param name="Radius">Its radius, or 0 for a bare trunk.</param>
/// <param name="Freshness">See <see cref="Plant.Freshness"/>.</param>
/// <param name="IsGrowing">See <see cref="Plant.IsGrowing"/>.</param>
/// <param name="AreaAfterGrowing">How big it was when it last grew.</param>
/// <param name="TrunkRadius">How far its trunk reaches, or null if it hasn't got one.</param>
/// <param name="BareFor">How long there's been nothing of it but its trunk, in seconds, or null if there's more.</param>
/// <param name="Starvation">See <see cref="Plant.Starvation"/>, or null for a plant with more to it than its trunk.</param>
/// <param name="RootRadius">What its trunk was called at first. Only read.</param>
internal sealed record PlantFile(float[] Position, float Radius, float Freshness, bool IsGrowing, float AreaAfterGrowing, float? TrunkRadius = null, float? BareFor = null, float? RootRadius = null, float? Starvation = null)
{
    public static PlantFile From(Plant plant)
        => new(Files.FromVector(plant.Position), plant.Radius, plant.Freshness, plant.IsGrowing, plant.AreaAfterGrowing, plant.HasTrunk ? plant.TrunkRadius : null, plant.BareFor, Starvation: plant.IsBare ? plant.Starvation : null);

    public Plant ToPlant(World world)
    {
        Plant plant = new(world, Files.ToVector(Position), Radius);
        plant.Restore(Freshness, IsGrowing, AreaAfterGrowing, TrunkRadius ?? RootRadius ?? 0, BareFor, Starvation ?? 0);

        return plant;
    }
}

/// <param name="Position">Where its middle is.</param>
/// <param name="Radius">Its radius.</param>
/// <param name="StartingRadius">What that was to begin with.</param>
/// <param name="Richness">See <see cref="Corpse.Richness"/>.</param>
internal sealed record CorpseFile(float[] Position, float Radius, float StartingRadius, float Richness)
{
    public static CorpseFile From(Corpse corpse) => new(Files.FromVector(corpse.Position), corpse.Radius, corpse.StartingRadius, corpse.Richness);

    public Corpse ToCorpse(World world) => new(world, Files.ToVector(Position), StartingRadius, Richness) { Radius = Radius };
}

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

/// <param name="Format">See <see cref="Files.Format"/>.</param>
/// <param name="Organs">Whatever changes about each of its organs, by organ and then by name: see <see cref="Evolution.Organs.StateAttribute"/>. Only those that have any.</param>
/// <param name="LivingDue">See <see cref="Evolution.Sabpole.LivingDue"/>.</param>
/// <param name="Drift">See <see cref="Evolution.Sabpole.Drift"/>.</param>
/// <param name="Health">See <see cref="Evolution.Sabpole.HealthBesidesAge"/>.</param>
/// <param name="IsAsleep">See <see cref="Evolution.Sabpole.IsAsleep"/>.</param>
/// <param name="Density">See <see cref="Evolution.Sabpole.Density"/>, which goes by how full its stomach was the last time it lived.</param>
internal sealed record StateFile(
    int Format,
    float[] Position,
    float Rotation,
    float[] Velocity,
    float AngularVelocity,
    float Age,
    float Exertion,
    float Radius,
    float Energy,
    OrderedDictionary<string, OrderedDictionary<string, float?>> Organs,
    BrainFile Brain,
    HistoryFile History,
    PregnancyFile? Pregnancy = null,
    float LivingDue = 0,
    float[]? Drift = null,
    float Health = 1,
    bool IsAsleep = false,
    float? Density = null);

internal sealed record PregnancyFile(float Elapsed, float Distance, float Grown, GenomeFile Child);

internal sealed record BrainFile(
    float ThinkingDue,
    OrderedDictionary<string, float> Outputs,
    OrderedDictionary<string, ConnectionStateFile> Connections,
    float? SatisfactionAverage = null,
    LearningFile? Learning = null);

/// <param name="Chance">How far chance alone would have had learning push any one weight, squared, by what it's finished trying out.</param>
/// <param name="NudgeDue">How long until it tries out some more, in seconds.</param>
/// <param name="Trying">What it's trying out.</param>
internal sealed record LearningFile(float Chance, float NudgeDue, NudgesFile[] Trying);

/// <param name="Seed">What they were picked from.</param>
/// <param name="Size">Their standard deviation.</param>
/// <param name="Age">How long they've been tried out for, in seconds.</param>
/// <param name="Left">How much of them hasn't been judged yet.</param>
/// <param name="Kept">How much of them learning has kept.</param>
internal sealed record NudgesFile(int Seed, float Size, float Age, float Left, float Kept);

/// <param name="Weight">What it is now.</param>
/// <param name="Nudge">What's being tried out on top of that.</param>
/// <param name="Push">How far learning would have moved it since birth if plasticity never held it back.</param>
internal sealed record ConnectionStateFile(float Weight, float Nudge = 0, float Push = 0);

internal sealed record HistoryFile(float StartingEnergy, float Eaten, OrderedDictionary<string, float> Spent, int Mothered = 0, int Fathered = 0, float EatenAsMeat = 0);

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
    public const int Format = 18;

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
