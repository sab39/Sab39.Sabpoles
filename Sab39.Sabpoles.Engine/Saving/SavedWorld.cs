using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// A world as saved: a zip of JSON files, one for the world, one for what a founder is, one for the history of its
/// population, and two for each sabpole. The rules and founder that count are the ones the world itself has, once it's been read.
/// </summary>
internal sealed record SavedWorld(WorldFile File, World World, IReadOnlyList<Sabpole> Sabpoles)
{
    /// <summary>
    /// How its population has changed since it started, or null if it doesn't say.
    /// </summary>
    public PopulationHistory? History { get; init; }

    private const string WorldName = "world.json";
    private const string HistoryName = "history.json";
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

        write(WorldName, File, FilesContext.Default.WorldFile);
        write(FounderName, World.Founder, FilesContext.Default.GenomeFile);
        if (History is not null) write(HistoryName, History.ToFile(), HistoryContext.Default.PopulationFile);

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
        var founder = ReadFounder(open);
        var (file, world) = Read(open, WorldName, FilesContext.Default.WorldFile, file =>
        {
            World world = new(CurrentRules(file, founder)) { Founder = founder };
            if (rules is not null) world.Change(rules);

            CheckWorld(file, world);
            return (file, world);
        });

        var present = names
            .Where(name => name.StartsWith(SabpolesFolder, StringComparison.Ordinal) && name.EndsWith(GenomeSuffix, StringComparison.Ordinal))
            .Select(name => name[SabpolesFolder.Length..^GenomeSuffix.Length])
            .Order(StringComparer.Ordinal)
            .ToList();

        List<Sabpole> sabpoles = [];
        foreach (var id in (file.Sabpoles ?? []).Intersect(present).Union(present))
        {
            var genome = Read(open, $"{SabpolesFolder}{id}{GenomeSuffix}", FilesContext.Default.GenomeFile, GenomeFiles.FromFile);
            sabpoles.Add(Read(open, $"{SabpolesFolder}{id}{StateSuffix}", FilesContext.Default.StateFile, state => Sabpole.FromFile(world, id, genome, state)));
        }

        return new(file, world, sabpoles) { History = ReadHistory(open) };
    }

    private static PopulationHistory? ReadHistory(Func<string, Stream?> open)
    {
        using var history = open(HistoryName);
        return history is null ? null : Read(_ => history, HistoryName, HistoryContext.Default.PopulationFile, PopulationHistory.FromFile);
    }

    /// <summary>
    /// A world with the settings a saved one has, and nothing else from it: its rules, and what a founder is.
    /// </summary>
    /// <remarks>
    /// Nothing else in the file is looked at, so it doesn't matter how big the world in it is, or whether
    /// there's one at all.
    /// </remarks>
    /// <param name="stream">The zip.</param>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static World ReadSettings(Stream stream)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Read);
        Stream? open(string name) => zip.GetEntry(name)?.Open();

        var founder = ReadFounder(open);
        return Read(open, WorldName, FilesContext.Default.WorldFile, file =>
        {
            Files.CheckFormat(file.Format);
            return new World(CurrentRules(file, founder)) { Founder = founder };
        });
    }

    /// <summary>
    /// Rules there used to be, with nothing in their place that goes by the same thing.
    /// </summary>
    private static readonly string[] gone = ["learningCost", "learningCostPerArea", "infertilityPerAverageDifference", "balancingLongestWait"];

    /// <summary>
    /// The rules in a file as they are now, whenever it was saved.
    /// </summary>
    /// <remarks>
    /// What a brain costs used to go by how much its neurons changed, and before that by body area too, so what
    /// neurons and connections cost becomes as much of that as it is in the built-in worlds. And each part a child has used to add a
    /// fraction of what its size came to in how long it's carried and what giving birth to it costs, so each becomes what that was for
    /// one of the founders as it's born.
    /// </remarks>
    private static OrderedDictionary<string, float> CurrentRules(WorldFile file, GenomeFile founder)
    {
        var rules = file.Rules ?? [];
        OrderedDictionary<string, float> current = [with(rules)];

        float typical(GeneDescriptor gene) => (founder.Genes[Files.Name(gene.Name)].Value.Min + founder.Genes[Files.Name(gene.Name)].Value.Max) / 2;
        var radius = typical(Genes.AdultRadius);
        var area = Growth.Area(radius);

        foreach (var name in gone) current.Remove(name);

        if (current.Remove("thinkingCostPerArea", out var perArea)) current["thinkingCost"] = perArea * area;
        if (current.Remove("thinkingCost", out var thinking))
        {
            current[Files.Name(nameof(WorldRules.NeuronCost))] = thinking / 16;
            current[Files.Name(nameof(WorldRules.ConnectionCost))] = thinking / 53;
        }

        if (current.Remove("complexityPerPart", out var perPart))
        {
            var birthArea = Growth.Area(radius * typical(Genes.BirthSize));
            WorldRules defaults = new();

            current[Files.Name(nameof(WorldRules.PregnancySecondsPerPart))]
                = perPart * birthArea * rules.GetValueOrDefault(Files.Name(nameof(WorldRules.PregnancySecondsPerArea)), defaults.PregnancySecondsPerArea);
            current[Files.Name(nameof(WorldRules.BirthCostPerPart))]
                = perPart * birthArea * rules.GetValueOrDefault(Files.Name(nameof(WorldRules.BirthCostPerArea)), defaults.BirthCostPerArea);
        }

        return current;
    }

    /// <summary>
    /// What a founder is, or the default if it doesn't say.
    /// </summary>
    private static GenomeFile ReadFounder(Func<string, Stream?> open)
    {
        using var founder = open(FounderName);
        if (founder is null) return Genesis.DefaultFounder;

        return Read(_ => founder, FounderName, FilesContext.Default.GenomeFile, genome =>
        {
            GenomeFiles.CheckFounder(genome);
            return genome;
        });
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

    private static void CheckWorld(WorldFile file, World world)
    {
        Files.CheckFormat(file.Format);

        var size = SabpolesSpace.WorldSize;
        if (file.Size is { } saved && Files.ToVector(saved) != size) throw new InvalidDataException($"The world has to be {size.X} by {size.Y}.");

        if (file.Random is { } random && (random.Algorithm != SeededRandom.Algorithm || SeededRandom.FromState(random.State) is null))
        {
            throw new InvalidDataException("Its random numbers aren't in a state this version can carry on from.");
        }

        var (columns, rows) = WorldGrid.SizeWith(world.Rules.GridSquareSize);
        var squares = columns * rows;
        if (file.Nourishment is { } nourishment && nourishment.Length != squares) throw new InvalidDataException($"It has to have nourishment for {squares} squares, not {nourishment.Length}.");

        foreach (var plant in file.Plants ?? []) Files.ToVector(plant.Position);
        if ((file.Touching ?? []).Any(pair => pair.Length != 2)) throw new InvalidDataException("Touching has to be pairs.");
    }
}
