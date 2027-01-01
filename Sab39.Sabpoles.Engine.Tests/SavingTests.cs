using System.IO.Compression;
using System.Numerics;
using System.Text.RegularExpressions;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class SavingTests
{
    private const long TickMillis = 4;

    /// <summary>
    /// Settings that get a population going and evolving fast, and eating plants down to their trunks.
    /// </summary>
    private static readonly Dictionary<string, float> rules = new()
    {
        ["founderBatch"] = 24,
        ["founderBatchInterval"] = 5,
        ["thicketArea"] = 1,
        ["energyMultiplier"] = 20,
        ["nourishmentDropMaxInterval"] = 1.5f,
        ["trunkFormingRadius"] = 0.8f,
    };

    private static SabpolesSession Start()
    {
        var session = SabpolesSession.Create(1, "lively", rules);
        session.Init();
        return session;
    }

    /// <summary>
    /// Runs a world for some more simulated seconds.
    /// </summary>
    /// <param name="session">The run.</param>
    /// <param name="elapsed">How much real time the run has had so far, which starts again when it's loaded.</param>
    /// <param name="seconds">How much longer to run it for.</param>
    private static long Run(SabpolesSession session, long elapsed, int seconds)
    {
        for (var i = 0; i < seconds * 1000 / TickMillis; i++) session.Tick(elapsed += TickMillis);
        return elapsed;
    }

    private static byte[] Save(SabpolesSession session)
    {
        MemoryStream stream = new();
        session.Save(stream);
        return stream.ToArray();
    }

    private static Dictionary<string, string> GetFiles(byte[] saved)
    {
        using ZipArchive zip = new(new MemoryStream(saved));
        return zip.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using StreamReader reader = new(entry.Open());
            return reader.ReadToEnd();
        });
    }

    private static void AssertSame(Dictionary<string, string> expected, Dictionary<string, string> actual)
    {
        CollectionAssert.AreEquivalent(expected.Keys, actual.Keys);
        foreach (var (name, text) in expected) Assert.AreEqual(text, actual[name], $"{name} is different.");
    }

    /// <summary>
    /// A history without how genetically different sabpoles are, since a loaded world starts comparing them again from the beginning. It's only
    /// for watching.
    /// </summary>
    private static string WithoutGenetics(string history) => Regex.Replace(history, @"""genetic\w+"":[^,}]*", "");

    [TestMethod]
    public void LoadedWorldCarriesOnExactly()
    {
        var original = Start();
        var elapsed = Run(original, 0, 60);
        var saved = Save(original);

        var loaded = SabpolesSession.Load(new MemoryStream(saved));
        loaded.Init();
        AssertSame(GetFiles(saved), GetFiles(Save(loaded)));

        Run(original, elapsed, 15);
        Run(loaded, 0, 15);

        var (expected, actual) = (GetFiles(Save(original)), GetFiles(Save(loaded)));
        foreach (var files in new[] { expected, actual }) files["history.json"] = WithoutGenetics(files["history.json"]);
        AssertSame(expected, actual);

        // Or this wouldn't be testing much.
        var sabpoles = original.CurrentSpace.Sabpoles.ToList();
        Assert.IsGreaterThan(1, sabpoles.Max(sabpole => sabpole.Phenotype.Generation));
        Assert.IsGreaterThan(5, sabpoles.SelectMany(sabpole => sabpole.Phenotype.Mutations.Mutations).DistinctBy(mutation => mutation.Id).Count());
        Assert.IsTrue(sabpoles.Any(sabpole => sabpole.Body.Pregnancy is not null));
        Assert.IsNotEmpty(original.World.Currents.Eddies.All);
        Assert.Contains("\"corpses\": [", GetFiles(saved)["world.json"]);
        Assert.IsGreaterThan(0, original.World.Grid.CorpseCount);
        Assert.IsTrue(original.World.Grid.Squares.Any(square => square.Plants.Any(plant => plant.IsBare)));
    }

    [TestMethod]
    public void HistoryCountsHuesAndEveryMeasureOfOrgans()
    {
        var session = Start();
        Run(session, 0, 20);

        var now = session.History.Latest!;
        Assert.IsGreaterThan(0, now.Population);
        Assert.AreEqual(now.Population, now[Spread.Hue].Total);
        Assert.IsLessThan(Spread.HueSteps, now[Spread.Hue].Highest);
        Assert.AreEqual(now.Population, now[Spread.Connections].Total);
        foreach (var measure in OrganMeasure.All) Assert.Contains(Spread.Of(measure), Spread.All);
    }

    /// <summary>
    /// A saved world with some of its files changed, or left out if they're null.
    /// </summary>
    private static MemoryStream WithFiles(byte[] saved, params (string Name, string? Text)[] changes)
    {
        var files = GetFiles(saved);
        foreach (var (name, text) in changes)
        {
            if (text is null) files.Remove(name); else files[name] = text;
        }

        MemoryStream stream = new();
        using (ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in files)
            {
                using StreamWriter writer = new(zip.CreateEntry(name).Open());
                writer.Write(text);
            }
        }

        return new(stream.ToArray());
    }

    [TestMethod]
    public void SabpoleCanBringItsOwnMutations()
    {
        var session = Start();
        Run(session, 0, 15);
        var saved = Save(session);
        var files = GetFiles(saved);
        var genome = files.First(file => file.Key.EndsWith(".genome.json", StringComparison.Ordinal));
        var state = files[genome.Key.Replace(".genome.", ".state.")];

        const string moved = "sabpoles/zzzzzzzz";
        const string mutation = """
            { "type": "GainConnection", "connection": { "target": "eat", "weight": 0.5 }, "origin": { "id": "abcdefgh", "sequence": 99, "hueShift": 1, "distance": 0.55, "organ": "bump" } }
            """;
        var newGenome = genome.Value.Replace("\"founder\"", "\"founder\", \"abcdefgh\"")
            .Replace("\"genes\": {", "\"genes\": { \"bump->eat\": { \"weight\": { \"value\": 0.5 }, \"plasticity\": { \"value\": 0.1 } },");

        var problem = Assert.ThrowsExactly<InvalidDataException>(() => SabpolesSession.Load(WithFiles(saved, ($"{moved}.genome.json", newGenome), ($"{moved}.state.json", state))));
        StringAssert.Contains(problem.Message, "abcdefgh");

        var loaded = SabpolesSession.Load(WithFiles(
            saved,
            ($"{moved}.genome.json", newGenome),
            ($"{moved}.state.json", state),
            ($"{moved}.mutations.json", $$"""{ "format": 18, "mutations": [{{mutation}}] }""")));
        loaded.Init();

        var sabpole = loaded.CurrentSpace.Sabpoles.Single(each => each.Id == "zzzzzzzz");
        Assert.IsTrue(sabpole.Phenotype.Mutations.Mutations.Any(each => each.Id == "abcdefgh"));

        // From then on it's one of the world's own.
        StringAssert.Contains(GetFiles(Save(loaded))["mutations.json"], "abcdefgh");
    }

    [TestMethod]
    public void WhetherSabpolesAreAsleepIsSaved()
    {
        var session = Start();
        Run(session, 0, 15);
        var saved = Save(session);
        var state = GetFiles(saved).First(file => file.Key.EndsWith(".state.json", StringComparison.Ordinal));
        Assert.Contains("\"isAsleep\": false", state.Value);

        var loaded = SabpolesSession.Load(WithFiles(saved, (state.Key, state.Value.Replace("\"isAsleep\": false", "\"isAsleep\": true"))));
        loaded.Init();

        Assert.ContainsSingle(loaded.CurrentSpace.Sabpoles.Where(sabpole => sabpole.IsAsleep));
        Assert.Contains("\"isAsleep\": true", GetFiles(Save(loaded))[state.Key]);
    }

    [TestMethod]
    public void UnknownTypesOfMutationAreRefused()
    {
        var session = Start();
        Run(session, 0, 1);
        var saved = Save(session);
        var mutations = GetFiles(saved)["mutations.json"];

        var problem = Assert.ThrowsExactly<InvalidDataException>(()
            => SabpolesSession.Load(WithFiles(saved, ("mutations.json", mutations.Replace("\"GainFins\"", "\"GainWings\"")))));
        StringAssert.Contains(problem.Message, "GainWings");
    }

    [TestMethod]
    public void LoadedWorldKeepsTheTypesOfMutationItHad()
    {
        var session = Start();
        Run(session, 0, 1);
        var saved = Save(session);
        var mutations = GetFiles(saved)["mutations.json"];

        var loaded = SabpolesSession.Load(WithFiles(saved, ("mutations.json", Regex.Replace(mutations, @"""GainFins"",\s*", ""))));

        Assert.HasCount(session.World.Get<MutationSettings>().Types.Length - 1, loaded.World.Get<MutationSettings>().Types);
        Assert.IsFalse(loaded.World.Get<MutationSettings>().Types.Any(type => type.Identifier == "GainFins"));
    }

    [TestMethod]
    public void SettingsLoadFromOlderFiles()
    {
        MemoryStream stream = new();
        using (ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using StreamWriter writer = new(zip.CreateEntry("world.json").Open());
            writer.Write("""{ "format": 9, "rules": { "waterDrag": 3, "dropHalvingPlantCover": 0.01, "gainChance": 0.5, "plantBlocking": 1.5, "thinkingCost": 1.6 } }""");
        }

        var session = SabpolesSession.Create(1);
        session.LoadSettings(new MemoryStream(stream.ToArray()));
        Assert.AreEqual(3, session.World.Rules.WaterDrag);
        Assert.AreEqual(0.01f, session.World.Rules.DropHalvingCover);

        Assert.AreEqual(3, SabpolesSession.Load(new MemoryStream(stream.ToArray())).World.Rules.WaterDrag);
    }

    [TestMethod]
    public void AgingByAreaBecomesAgingByHowMuchTheyCanHold()
    {
        MemoryStream stream = new();
        using (ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using StreamWriter writer = new(zip.CreateEntry("world.json").Open());
            writer.Write("""{ "format": 17, "rules": { "agingEnergy": 3, "energyPerArea": 2 } }""");
        }

        Assert.AreEqual(1.5f, SabpolesSession.Load(new MemoryStream(stream.ToArray())).World.Get<BodySettings>().AgingExertion);
    }

    [TestMethod]
    public void HowLongMothersCouldWaitInSecondsIsForgotten()
    {
        MemoryStream stream = new();
        using (ZipArchive zip = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using StreamWriter writer = new(zip.CreateEntry("world.json").Open());
            writer.Write("""{ "format": 14, "rules": { "pregnancyPatience": 60, "pregnancyComfort": 0.25, "pregnancySecondsPerArea": 0.9, "noDroppingPopulation": 80 }, "founding": { "isDropping": true, "isFounding": true, "sinceBatch": 0, "untilDrop": 1 } }""");
        }

        var rules = SabpolesSession.Load(new MemoryStream(stream.ToArray())).World.Get<ReproductionSettings>();
        ReproductionSettings usual = new();
        Assert.AreEqual(usual.PregnancySecondsPerArea, rules.PregnancySecondsPerArea);
        Assert.AreEqual(usual.PregnancyPatienceFraction, rules.PregnancyPatienceFraction);
    }

    [TestMethod]
    public void NourishmentDropsLessTheMorePlantsAndCorpsesThereAreButNeverStops()
    {
        WorldRules rules = new();
        float rate(float cover) => SabpolesSpace.GetDroppingRate(cover, rules);

        Assert.AreEqual(1, rate(0));
        Assert.AreEqual((1 + rules.LeastDropping) / 2, rate(rules.DropHalvingCover), 0.001f);
        Assert.IsLessThan(rate(0.001f), rate(0.002f));
        Assert.AreEqual(rules.LeastDropping, rate(1), 0.001f);
    }

    [TestMethod]
    public void ClustersAreSeparateThicketsWithEnoughSabpolesInThem()
    {
        var world = Settings.CreateWorld();
        Random random = new(1);

        void addCluster(Vector2 centre, int sabpoles)
        {
            for (var i = 0; i < 4; i++) world.Grid.AddPlant(new(world, centre + new Vector2(20 * i, 0), 2));
            for (var i = 0; i < sabpoles; i++) world.Grid.AddThing(new Sabpole(world, Founders.Create(world, random), 1, 1) { Position = centre + new Vector2(i, 0) });
        }

        addCluster(new(100, 100), 12);
        Assert.AreEqual(1, Clusters.Count(world.Grid, world.Rules));

        // One that's far away counts, but not one with hardly anybody in it.
        addCluster(new(500, 400), 12);
        addCluster(new(700, 200), 3);
        Assert.AreEqual(2, Clusters.Count(world.Grid, world.Rules));

        // One that reaches the first round the edge of the world is part of it.
        addCluster(new(880, 100), 12);
        addCluster(new(40, 100), 0);
        Assert.AreEqual(2, Clusters.Count(world.Grid, world.Rules));
    }
    [TestMethod]
    public void SettingsRoundTrip()
    {
        var session = SabpolesSession.Create(1, rules: rules);
        MemoryStream stream = new();
        session.SaveSettings(stream);

        var other = SabpolesSession.Create(1, "lively");
        other.LoadSettings(new MemoryStream(stream.ToArray()));

        foreach (var rule in Settings.All) Assert.AreEqual(rule[session.World], rule[other.World], rule.Name);
    }
}
