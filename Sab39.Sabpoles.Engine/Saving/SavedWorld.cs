using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// A world as saved: a zip of JSON files, one for the world, one for what a founder is, and two for
/// each sabpole.
/// </summary>
internal sealed record SavedWorld(WorldFile World, GenomeFile Founder, IReadOnlyList<Sabpole> Sabpoles)
{
    private const string WorldName = "world.json";
    public const string FounderName = "founder.genome.json";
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
        write(FounderName, Founder, FilesContext.Default.GenomeFile);

        foreach (var sabpole in Sabpoles)
        {
            write($"{SabpolesFolder}{sabpole.Id}{GenomeSuffix}", GenomeFiles.ToFile(sabpole.Genome), FilesContext.Default.GenomeFile);
            write($"{SabpolesFolder}{sabpole.Id}{StateSuffix}", sabpole.ToFile(), FilesContext.Default.StateFile);
        }
    }

    /// <param name="stream">The zip.</param>
    /// <param name="rules">Rules to have instead of the saved ones.</param>
    /// <inheritdoc cref="Read(Func{string, Stream}, IEnumerable{string}, IReadOnlyDictionary{string, float})"/>
    public static SavedWorld Read(Stream stream, IReadOnlyDictionary<string, float>? rules)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Read);
        return Read(name => zip.GetEntry(name)?.Open(), zip.Entries.Select(entry => entry.FullName), rules);
    }

    /// <summary>
    /// Reads a saved world without changing anything outside it, so that one that can't be read
    /// leaves whatever is running as it was.
    /// </summary>
    /// <remarks>
    /// The sabpoles are in the order the world lists them, then any it doesn't list, by ID.
    /// </remarks>
    /// <param name="open">Opens a file by name, or null if there isn't one.</param>
    /// <param name="names">The names of all the files, or at least the sabpoles'.</param>
    /// <param name="rules">Rules to have instead of the saved ones.</param>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static SavedWorld Read(Func<string, Stream?> open, IEnumerable<string> names, IReadOnlyDictionary<string, float>? rules)
    {
        var world = Read(open, WorldName, FilesContext.Default.WorldFile, file =>
        {
            var changed = file with { Rules = Rules.WithDefaults(file.Rules ?? [], rules ?? new Dictionary<string, float>()) };
            CheckWorld(changed);
            return changed;
        });

        var founder = Genesis.DefaultFounder;
        using (var founderFile = open(FounderName))
        {
            if (founderFile is not null)
            {
                founder = Read(_ => founderFile, FounderName, FilesContext.Default.GenomeFile, file =>
                {
                    GenomeFiles.CheckFounder(file);
                    return file;
                });
            }
        }

        var present = names
            .Where(name => name.StartsWith(SabpolesFolder, StringComparison.Ordinal) && name.EndsWith(GenomeSuffix, StringComparison.Ordinal))
            .Select(name => name[SabpolesFolder.Length..^GenomeSuffix.Length])
            .Order(StringComparer.Ordinal)
            .ToList();

        List<Sabpole> sabpoles = [];
        foreach (var id in (world.Sabpoles ?? []).Intersect(present).Union(present))
        {
            var genome = Read(open, $"{SabpolesFolder}{id}{GenomeSuffix}", FilesContext.Default.GenomeFile, GenomeFiles.FromFile);
            sabpoles.Add(Read(open, $"{SabpolesFolder}{id}{StateSuffix}", FilesContext.Default.StateFile, file => Sabpole.FromFile(id, genome, file)));
        }

        return new(world, founder, sabpoles);
    }

    private static TResult Read<TFile, TResult>(Func<string, Stream?> open, string name, JsonTypeInfo<TFile> type, Func<TFile, TResult> convert)
        where TFile : class
    {
        using var stream = open(name) ?? throw new InvalidDataException($"There's no {name} in it.");

        try
        {
            using var json = JsonDocument.Parse(stream);

            // Before anything else, since a file in another format might not have the same things in it.
            if (json.RootElement.TryGetProperty("format", out var format) && format.TryGetInt32(out var number)) Files.CheckFormat(number);

            return convert(json.Deserialize(type) ?? throw new InvalidDataException("There's nothing in it."));
        }
        catch (Exception problem) when (problem is JsonException or InvalidDataException or InvalidOperationException)
        {
            throw new InvalidDataException($"{name}: {problem.Message}", problem);
        }
    }

    private static void CheckWorld(WorldFile world)
    {
        Files.CheckFormat(world.Format);

        var size = SabpolesSpace.WorldSize;
        if (world.Size is { } saved && Files.ToVector(saved) != size) throw new InvalidDataException($"The world has to be {size.X} by {size.Y}.");

        if (world.Random is { } random && (random.Algorithm != SeededRandom.Algorithm || SeededRandom.FromState(random.State) is null))
        {
            throw new InvalidDataException("Its random numbers aren't in a state this version can carry on from.");
        }

        var squareSize = world.Rules![Files.Name(nameof(WorldRules.GridSquareSize))];
        var squares = float.Ceiling(size.X / squareSize) * float.Ceiling(size.Y / squareSize);
        if (world.Nourishment is { } nourishment && nourishment.Length != squares) throw new InvalidDataException($"It has to have nourishment for {squares} squares, not {nourishment.Length}.");

        foreach (var plant in world.Plants ?? []) Files.ToVector(plant.Position);
        if ((world.Touching ?? []).Any(pair => pair.Length != 2)) throw new InvalidDataException("Touching has to be pairs.");
    }
}
