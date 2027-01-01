using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// A world as saved: a zip of JSON files, one for the world, one for the history of its population, one for all of its sabpoles' mutations, and two
/// for each sabpole. The rules that count are the ones the world itself has, once it's been read.
/// </summary>
/// <remarks>
/// A sabpole can have a file of mutations of its own too, for any that the world's doesn't have, so that one can be put into another world.
/// </remarks>
internal sealed record SavedWorld(WorldFile File, World World, IReadOnlyList<Sabpole> Sabpoles)
{
    /// <summary>
    /// How its population has changed since it started, or null if it doesn't say.
    /// </summary>
    public PopulationHistory? History { get; init; }

    private const string WorldName = "world.json";
    private const string HistoryName = "history.json";
    private const string FounderName = "founder.genome.json";
    private const string SabpolesFolder = "sabpoles/";
    private const string MutationsName = "mutations.json";
    private const string GenomeSuffix = ".genome.json";
    private const string StateSuffix = ".state.json";
    private const string MutationsSuffix = ".mutations.json";

    public void Write(Stream stream)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true);

        void write<T>(string name, T file, JsonTypeInfo<T> type)
        {
            using var entry = zip.CreateEntry(name).Open();
            JsonSerializer.Serialize(entry, file, type);
        }

        write(WorldName, File, FilesContext.Default.WorldFile);
        if (History is not null) write(HistoryName, History.ToFile(), HistoryContext.Default.PopulationFile);

        // Settings on their own have nothing to do with evolution.
        if (File.Random is null) return;

        using (var entry = zip.CreateEntry(MutationsName).Open())
        {
            GenomeFiles.Write(entry, GenomeFiles.MutationsOf(World, Sabpoles));
        }

        foreach (var sabpole in Sabpoles)
        {
            write($"{SabpolesFolder}{sabpole.Id}{GenomeSuffix}", GenomeFiles.ToFile(sabpole.Phenotype), FilesContext.Default.GenomeFile);
            write($"{SabpolesFolder}{sabpole.Id}{StateSuffix}", StateFiles.ToFile(sabpole), FilesContext.Default.StateFile);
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
        var present = names
            .Where(name => name.StartsWith(SabpolesFolder, StringComparison.Ordinal) && name.EndsWith(GenomeSuffix, StringComparison.Ordinal))
            .Select(name => name[SabpolesFolder.Length..^GenomeSuffix.Length])
            .Order(StringComparer.Ordinal)
            .ToList();

        var founder = ReadFounderSize(open);
        var (file, world) = Read(open, WorldName, FilesContext.Default.WorldFile, file =>
        {
            var world = Settings.CreateWorld(GetCurrentRules(file, founder));
            if (rules is not null) world.Change(rules);

            CheckWorld(file, world);
            if (present.Count > 0 && file.Format < Files.Format)
            {
                throw new InvalidDataException("Its sabpoles are from an older version. Its settings can still be loaded on their own.");
            }

            return (file, world);
        }, Files.OldestSettingsFormat);

        Dictionary<MutationId, IMutation> mutations = [];
        if (ReadMutations(open, MutationsName) is { } shared)
        {
            AddMutations(mutations, shared);
            if (shared.Types is { } types) world.Get<MutationSettings>().Types = [.. types.Select(FindMutationType)];
        }

        List<Sabpole> sabpoles = [];
        foreach (var id in (file.Sabpoles ?? []).Intersect(present).Union(present))
        {
            var known = mutations;
            if (ReadMutations(open, $"{SabpolesFolder}{id}{MutationsSuffix}") is { } own)
            {
                known = [with(mutations)];
                AddMutations(known, own);
            }

            var phenotype = Read(open, $"{SabpolesFolder}{id}{GenomeSuffix}", FilesContext.Default.GenomeFile, genome => GenomeFiles.FromFile(genome, world, known));
            sabpoles.Add(Read(open, $"{SabpolesFolder}{id}{StateSuffix}", FilesContext.Default.StateFile, state => StateFiles.FromFile(world, id, phenotype, state, known)));
        }

        return new(file, world, sabpoles) { History = ReadHistory(open) };
    }

    private static MutationsFile? ReadMutations(Func<string, Stream?> open, string name)
    {
        using var stream = open(name);
        return stream is null ? null : Read(_ => stream, name, GenomeFiles.ReadMutations, file => file);
    }

    /// <summary>
    /// Adds mutations to those there are already. If one's there already, it's the same one.
    /// </summary>
    private static void AddMutations(Dictionary<MutationId, IMutation> mutations, MutationsFile file)
    {
        foreach (var mutation in file.Mutations) mutations.TryAdd(mutation.Id, mutation);
    }

    private static IMutationType FindMutationType(string identifier)
        => MutationTypes.All.FirstOrDefault(type => type.Identifier == identifier)
            ?? throw new InvalidDataException($"{MutationsName}: This version has no {identifier} mutations.");

    private static PopulationHistory? ReadHistory(Func<string, Stream?> open)
    {
        using var history = open(HistoryName);
        return history is null ? null : Read(_ => history, HistoryName, HistoryContext.Default.PopulationFile, PopulationHistory.FromFile, Files.OldestSettingsFormat);
    }

    /// <summary>
    /// A world with the settings a saved one has, and nothing else from it: its rules.
    /// </summary>
    /// <remarks>
    /// Nothing else in the file is looked at, so it doesn't matter how big the world in it is, or whether
    /// there's one at all, or what sabpoles were like when it was saved.
    /// </remarks>
    /// <param name="stream">The zip.</param>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static World ReadSettings(Stream stream)
    {
        using ZipArchive zip = new(stream, ZipArchiveMode.Read);
        Stream? open(string name) => zip.GetEntry(name)?.Open();

        var founder = ReadFounderSize(open);
        return Read(open, WorldName, FilesContext.Default.WorldFile, file =>
        {
            Files.CheckFormat(file.Format, Files.OldestSettingsFormat);
            return Settings.CreateWorld(GetCurrentRules(file, founder));
        }, Files.OldestSettingsFormat);
    }

    /// <summary>
    /// Rules that used to be called something else, mostly from when trunks were roots, or from before corpses counted towards how often nourishment drops.
    /// </summary>
    private static readonly (string Old, string Name)[] renamed =
    [
        ("maxTurnSpeed", nameof(MovementSettings.NoticeableTurnSpeed)),
        ("rootingRadius", nameof(WorldRules.TrunkFormingRadius)),
        ("rootRadiusFraction", nameof(WorldRules.TrunkRadiusFraction)),
        ("rootApparentSize", nameof(WorldRules.TrunkApparentSize)),
        ("rootStarvingTime", nameof(WorldRules.TrunkStarvingTime)),
        ("rootedDyingNourishmentPerArea", nameof(WorldRules.TrunkedDyingNourishmentPerArea)),
        ("dyingRootsNourishmentPerArea", nameof(WorldRules.DyingTrunkNourishmentPerArea)),
        ("dropHalvingPlantCover", nameof(WorldRules.DropHalvingCover)),
    ];

    /// <summary>
    /// Rules there used to be, with nothing in their place that goes by the same thing.
    /// </summary>
    private static readonly string[] gone =
    [
        "turnResponseTime",
        "nudgeMemory",
        "learningNoiseSize",
        "learningCost",
        "learningCostPerArea",
        "infertilityPerAverageDifference",
        "balancingLongestWait",
        "hardcodedSatisfaction",
        "complexityGrowth",
        "structuralDifference",
        "neuronSplitChance",
        "eyeSplitChance",
        "coneSplitChance",
        "neuronLossChance",
        "neuronFormChance",
        "newNeuronMultiplyChance",
        "newNeuronChangeChance",
        "newNeuronHighestChance",
        "newNeuronLowestChance",
        "addConnectionChance",
        "dropConnectionChance",
        "gainChance",
        "firstEyeChance",
        "lossChance",
        "plantBlocking",
        "eddyArcDepth",
        "renourishingPopulation",
        "fullDroppingPopulation",
        "noDroppingPopulation",
        "pregnancyComfort",
        "blankLossBoost",
        "digestionPerArea",
        "corpseSustenance",
        "corpseEnergySustenance",
        "stomachCapacityPerArea",
        "halfMeatScent",
        "stomachStorageShare",
        "vividCorpseRichness",
        "clawMovingCostPerArea",
        "corpseHalvingStomach",
        "stomachSizeDistance",
        "mostDistantStomach",
    ];

    /// <summary>
    /// The rules in a file as they are now, whenever it was saved.
    /// </summary>
    /// <remarks>
    /// What a brain costs used to go by how much its neurons changed, and before that by body area too, so what
    /// neurons and connections cost becomes as much of that as it is in the built-in worlds. And each part a child has used to add a
    /// fraction of what its size came to in how long it's carried and what giving birth to it costs, so each becomes what that was for
    /// one of the founders as it's born. And how long a mother could wait used to be in seconds, with pregnancies much shorter than that, so both how long she can wait and
    /// how long they last become what they usually are now. And aging used to go by how much energy was spent for each unit of body area, rather than out of how much a
    /// sabpole can hold.
    /// </remarks>
    private static OrderedDictionary<string, float> GetCurrentRules(WorldFile file, (float AdultRadius, float BirthSize) founder)
    {
        var rules = file.Rules ?? [];
        OrderedDictionary<string, float> current = [with(rules)];

        var area = Circle.Area(founder.AdultRadius);

        foreach (var name in gone) current.Remove(name);
        foreach (var (old, name) in renamed)
        {
            if (current.Remove(old, out var value)) current[Files.Name(name)] = value;
        }

        if (current.Remove("thinkingCostPerArea", out var perArea)) current["thinkingCost"] = perArea * area;
        if (current.Remove("thinkingCost", out var thinking))
        {
            current[Files.Name(nameof(BrainSettings.NeuronCost))] = thinking / 16;
            current[Files.Name(nameof(BrainSettings.ConnectionCost))] = thinking / 53;
        }

        if (current.Remove("complexityPerPart", out var perPart))
        {
            var birthArea = Circle.Area(founder.AdultRadius * founder.BirthSize);
            ReproductionSettings defaults = new();

            current[Files.Name(nameof(ReproductionSettings.PregnancySecondsPerPart))]
                = perPart * birthArea * rules.GetValueOrDefault(Files.Name(nameof(ReproductionSettings.PregnancySecondsPerArea)), defaults.PregnancySecondsPerArea);
            current[Files.Name(nameof(ReproductionSettings.BirthCostPerPart))]
                = perPart * birthArea * rules.GetValueOrDefault(Files.Name(nameof(ReproductionSettings.BirthCostPerArea)), defaults.BirthCostPerArea);
        }

        if (current.Remove("agingEnergy", out var agingEnergy))
        {
            current[Files.Name(nameof(BodySettings.AgingExertion))] = agingEnergy / rules.GetValueOrDefault(Files.Name(nameof(BodySettings.EnergyPerArea)), new BodySettings().EnergyPerArea);
        }

        // From when growing back used some up, and needed this much more.
        if (current.Remove("regrowthReserve", out var reserve)) current[Files.Name(nameof(WorldRules.RegrowthNourishment))] += reserve;

        if (current.Remove("pregnancyPatience")) current.Remove(Files.Name(nameof(ReproductionSettings.PregnancySecondsPerArea)));

        return current;
    }

    /// <summary>
    /// How big founders were in a world from when that was saved with it, for <see cref="GetCurrentRules"/>, or how big they mostly were before that if it doesn't
    /// say.
    /// </summary>
    private static (float AdultRadius, float BirthSize) ReadFounderSize(Func<string, Stream?> open)
    {
        using var founder = open(FounderName);
        if (founder is null) return (4, 0.58f);

        try
        {
            using var json = JsonDocument.Parse(founder);
            var genes = json.RootElement.GetProperty("genes");
            return (typical("adultRadius"), typical("birthSize"));

            float typical(string name)
            {
                var value = genes.GetProperty(name).GetProperty("value");
                return value.ValueKind is JsonValueKind.Array ? (value[0].GetSingle() + value[1].GetSingle()) / 2 : value.GetSingle();
            }
        }
        catch (Exception problem) when (problem is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        {
            throw new InvalidDataException($"{FounderName}: {problem.Message}", problem);
        }
    }

    private static TResult Read<TFile, TResult>(Func<string, Stream?> open, string name, JsonTypeInfo<TFile> type, Func<TFile, TResult> convert, int oldestFormat = Files.Format)
        where TFile : class
        => Read(open, name, json => json.Deserialize(type) ?? throw new InvalidDataException("There's nothing in it."), convert, oldestFormat);

    private static TResult Read<TFile, TResult>(Func<string, Stream?> open, string name, Func<JsonDocument, TFile> deserialize, Func<TFile, TResult> convert, int oldestFormat = Files.Format)
    {
        using var stream = open(name) ?? throw new InvalidDataException($"There's no {name} in it.");

        try
        {
            using var json = JsonDocument.Parse(stream);

            // Before anything else, since a file in another format might not have the same things in it.
            if (json.RootElement.TryGetProperty("format", out var format) && format.TryGetInt32(out var number)) Files.CheckFormat(number, oldestFormat);

            return convert(deserialize(json));
        }
        catch (Exception problem) when (problem is JsonException or InvalidDataException or InvalidOperationException or ArgumentException)
        {
            throw new InvalidDataException($"{name}: {problem.Message}", problem);
        }
    }

    private static void CheckWorld(WorldFile file, World world)
    {
        Files.CheckFormat(file.Format, Files.OldestSettingsFormat);

        var size = Torus.Size;
        if (file.Size is { } saved && Files.ToVector(saved) != size) throw new InvalidDataException($"The world has to be {size.X} by {size.Y}.");

        if (file.Random is { } random && (random.Algorithm != SeededRandom.Algorithm || SeededRandom.FromState(random.State) is null))
        {
            throw new InvalidDataException("Its random numbers aren't in a state this version can carry on from.");
        }

        var (columns, rows) = WorldGrid.SizeWith(world.Rules.GridSquareSize);
        var squares = columns * rows;
        foreach (var each in new[] { file.Nourishment, file.LatelyFromLiving, file.LatelyFromDying })
        {
            if (each is not null && each.Length != squares) throw new InvalidDataException($"It has to have nourishment for {squares} squares, not {each.Length}.");
        }

        if (file.Currents is { } currents)
        {
            if (currents.SteadyCover.Length != squares || currents.VaryingCover.Length != squares) throw new InvalidDataException($"It has to have currents for {squares} squares.");
            foreach (var eddy in currents.Eddies) Files.ToVector(eddy.Centre);
        }

        foreach (var plant in file.Plants ?? []) Files.ToVector(plant.Position);
        foreach (var corpse in file.Corpses ?? []) Files.ToVector(corpse.Position);
        if ((file.Touching ?? []).Any(pair => pair.Length != 2)) throw new InvalidDataException("Touching has to be pairs.");
    }
}
