using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// A world as saved: a zip of JSON files, one for the world and two for each sabpole.
/// </summary>
internal sealed record SavedWorld(WorldFile World, IReadOnlyList<Sabpole> Sabpoles)
{
    private const string WorldName = "world.json";
    private const string SabpolesFolder = "sabpoles/";
    private const string GenomeSuffix = ".genome.json";
    private const string StateSuffix = ".state.json";

    public void Write(Stream stream)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true);

        void write<T>(string name, T file, JsonTypeInfo<T> type)
        {
            using var entry = zip.CreateEntry(name).Open();
            JsonSerializer.Serialize(entry, file, type);
        }

        write(WorldName, World, FilesContext.Default.WorldFile);

        foreach (var sabpole in Sabpoles)
        {
            write($"{SabpolesFolder}{sabpole.Id}{GenomeSuffix}", GenomeFiles.ToFile(sabpole.Genome, PlasticityRule.Current), FilesContext.Default.GenomeFile);
            write($"{SabpolesFolder}{sabpole.Id}{StateSuffix}", sabpole.ToFile(PlasticityRule.Current), FilesContext.Default.StateFile);
        }
    }

    /// <summary>
    /// Reads a saved world without changing anything outside it, so that one that can't be read
    /// leaves whatever is running as it was.
    /// </summary>
    /// <remarks>
    /// The sabpoles are in the order the world lists them, then any it doesn't list, by ID.
    /// </remarks>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static SavedWorld Read(Stream stream)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Read);

        var world = Read(zip, WorldName, FilesContext.Default.WorldFile, file =>
        {
            CheckWorld(file);
            return file;
        });

        var rules = Rules.WithDefaults(world.Rules);
        PlasticityRule plasticity = new(rules[Files.Name(nameof(FixedForNow.DriftDampingFraction))], rules[Files.Name(nameof(FixedForNow.DriftDampingFloor))]);

        var present = zip.Entries
            .Select(entry => entry.FullName)
            .Where(name => name.StartsWith(SabpolesFolder, StringComparison.Ordinal) && name.EndsWith(GenomeSuffix, StringComparison.Ordinal))
            .Select(name => name[SabpolesFolder.Length..^GenomeSuffix.Length])
            .Order(StringComparer.Ordinal)
            .ToList();

        List<Sabpole> sabpoles = [];
        foreach (var id in world.Sabpoles.Intersect(present).Union(present))
        {
            var genome = Read(zip, $"{SabpolesFolder}{id}{GenomeSuffix}", FilesContext.Default.GenomeFile, file => GenomeFiles.FromFile(file, plasticity));
            sabpoles.Add(Read(zip, $"{SabpolesFolder}{id}{StateSuffix}", FilesContext.Default.StateFile, file => Sabpole.FromFile(id, genome, file, plasticity)));
        }

        return new(world, sabpoles);
    }

    private static TResult Read<TFile, TResult>(ZipArchive zip, string name, JsonTypeInfo<TFile> type, Func<TFile, TResult> convert)
        where TFile : class
    {
        var entry = zip.GetEntry(name) ?? throw new InvalidDataException($"There's no {name} in it.");

        try
        {
            using var stream = entry.Open();
            return convert(JsonSerializer.Deserialize(stream, type) ?? throw new InvalidDataException("There's nothing in it."));
        }
        catch (Exception problem) when (problem is JsonException or InvalidDataException)
        {
            throw new InvalidDataException($"{name}: {problem.Message}", problem);
        }
    }

    private static void CheckWorld(WorldFile world)
    {
        Files.CheckFormat(world.Format);

        if (Files.ToVector(world.Size) != SabpolesSpace.WorldSize)
        {
            throw new InvalidDataException($"The world has to be {SabpolesSpace.WorldSize.X} by {SabpolesSpace.WorldSize.Y}.");
        }

        if (world.Random.Algorithm != SeededRandom.Algorithm || SeededRandom.FromState(world.Random.State) is null)
        {
            throw new InvalidDataException("Its random numbers aren't in a state this version can carry on from.");
        }

        var squareSize = Rules.WithDefaults(world.Rules)[Files.Name(nameof(WorldRules.GridSquareSize))];
        var squares = float.Ceiling(world.Size[0] / squareSize) * float.Ceiling(world.Size[1] / squareSize);
        if (world.Nourishment.Length != squares) throw new InvalidDataException($"It has to have nourishment for {squares} squares, not {world.Nourishment.Length}.");

        foreach (var plant in world.Plants) Files.ToVector(plant.Position);
        if (world.Touching.Any(pair => pair.Length != 2)) throw new InvalidDataException("Touching has to be pairs.");
    }
}
