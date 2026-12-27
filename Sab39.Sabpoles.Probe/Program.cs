using System.Globalization;
using System.Text.Json;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Engine.Brains;
using Sab39.Sabpoles.Probe.Searching;

// Runs the simulation headlessly from a seed, ticked exactly as the browser's clock ticks it, and
// reports on it as it goes. Same seed, same tick, same rules: same world as a visual run.
//
//   Sab39.Sabpoles.Probe [--seed N] [--seconds S] [--every R]
//
// --genesis NAME: what the world starts from, one of Genesis.Names, or a saved world's file to carry on
// from, with --seed replacing its seed if given. Seconds count from when the world began.
// --list-rules: every settable rule in WorldRules and FixedForNow and its value, as JSON, then stop.
// --set Name=Value: changes a rule before the run starts; as many as wanted.
// --result FILE: when the run ends, appends what came of it to FILE as one line of JSON, with the
// rules it changed and every rule's value as the run had it.
// --save FILE: when the run ends, however it ends, saves the world to FILE, to load or carry on from.
// --save-every S: saves it every S simulated seconds too, so that a run that's cut short can be carried on
// from the last of them, or what led up to something looked into. Each goes beside FILE, with how many
// seconds in it was in its name: world.t300.sabpoles for world.sabpoles.
// --keep N: how many of those to keep, the most recent (default 5).
// --snapshot S: how often that records the living population by generation (default 30 s).
// --stop-on-refounding: ends the run as soon as founding starts again after the population was
// first established, the population having fallen below WorldRules.RefoundingPopulation. Where founding fades
// instead of stopping, as in gentle, being established is only having had enough sabpoles for no founders.
// --established-at N: that it only counts as established once there have been this many sabpoles, however long ago, even before a
// world that's carried on from was saved.
//
// If the first argument is search, report or judge, it does something else altogether: see SearchCommand.

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

if (SearchCommand.Run(args)) return;

var rules = RuleDescriptor.All.ToDictionary(rule => rule.Name);

if (args.Contains("--list-rules"))
{
    Console.WriteLine(JsonSerializer.Serialize(ruleValues(new())));
    return;
}

Dictionary<string, float> changedRules = [];
foreach (var setting in args.Zip(args.Skip(1)).Where(pair => pair.First == "--set").Select(pair => pair.Second))
{
    var (name, text) = setting.IndexOf('=') is var equals and >= 0 ? (setting[..equals], setting[(equals + 1)..]) : (setting, "");
    if (!rules.ContainsKey(name)) throw new ArgumentException($"No settable rule called {name}.");

    changedRules[name] = float.Parse(text, CultureInfo.InvariantCulture);
}

var seed = option("--seed", 1);
var seconds = option("--seconds", 600);
var every = option("--every", 60);
var snapshotEvery = option("--snapshot", 30);
var resultPath = textOption("--result");
var savePath = textOption("--save");
var saveEvery = option("--save-every", 0);
var keep = option("--keep", 5);
var stopOnRefounding = args.Contains("--stop-on-refounding");
var establishedPopulation = option("--established-at", 0);

const long tickMillis = 4;

var genesis = textOption("--genesis") ?? Genesis.Classic;
var newRules = changedRules.ToDictionary(pair => rules[pair.Key].FileName, pair => pair.Value);

SabpolesSession session;
if (File.Exists(genesis))
{
    using var file = File.OpenRead(genesis);
    session = SabpolesSession.Load(file, textOption("--seed") is null ? null : seed, newRules);
    seed = session.Seed;
}
else
{
    session = SabpolesSession.Create(seed, genesis, newRules);
}

session.Init();

var space = session.CurrentSpace;
CollisionTally tally = new();
space.Collided += (_, collision) => tally.Add(collision);

// The ages sabpoles died at, since the last report.
List<float> deaths = [];
space.Died += (_, sabpole) => deaths.Add(sabpole.Age);

// --deaths: every death as it happens, with what might explain it.
if (args.Contains("--deaths"))
{
    space.Died += (_, sabpole) => Console.WriteLine(
        $"  died t {session.TotalMillis / 1000f:F1} s: generation {sabpole.Genome.Generation}, age {sabpole.Age:F1} s, radius {sabpole.Radius:F2} of {sabpole.Genome.AdultRadius:F2}, "
        + $"fertility underfoot {space.Fertility(sabpole.Position):F2}, {(sabpole.Pregnancy is null ? "not pregnant" : "pregnant")}; started with {sabpole.StartingEnergy:F1}, ate {sabpole.Eaten:F1}, spent "
        + string.Join(", ", Enum.GetValues<Sabpole.EnergyUse>().Where(use => sabpole.Spent(use) >= 0.05f).Select(use => $"{use} {sabpole.Spent(use):F1}")));
}

Console.WriteLine($"{genesis}, seed {seed}, {seconds} s, reporting every {every} s");
if (changedRules.Count > 0) Console.WriteLine($"rules changed: {string.Join(", ", changedRules.Select(pair => $"{pair.Key}={pair.Value:G6}"))}");

// What the result records: when the population was first established, when founding first started
// again after that, and the living population by generation now and then.
float? establishedAt = null;
float? refoundedAt = null;
var outcome = "survived";
var maxGeneration = 0;
var peakPopulation = 0;
int? lowestEstablished = null;

// What happened between one snapshot and the next: every collision by what came of it, and deaths.
Dictionary<Mating.Outcome, int> snapshotCollisions = [];
var snapshotDeaths = 0;
space.Collided += (_, collision) => snapshotCollisions[collision.Outcome] = snapshotCollisions.GetValueOrDefault(collision.Outcome) + 1;
space.Died += (_, _) => snapshotDeaths++;
List<object> snapshots = [];
var nextSnapshot = 0L;


long elapsed = 0;
var nextReport = (long)every * 1000;
var nextSave = session.TotalMillis + (saveEvery * 1000L);

// --timing S: every S simulated seconds, how long they took in real time and what the world held.
// --slowest X: stop once a stretch runs X times slower than real time (default 20), so a run
// that's bogging down ends rather than crawling on.
var timing = option("--timing", 0);
var slowest = option("--slowest", 20);
var nextTiming = (long)timing * 1000;
var stretch = System.Diagnostics.Stopwatch.StartNew();
var hadPopulation = false;

// The session's own time starts at the first tick, which is one step in.
while (session.Ticks == 0 || session.TotalMillis < (long)seconds * 1000)
{
    // Exactly what GameClock does per step: a fixed 4 ms, whatever real time it took.
    elapsed += tickMillis;
    session.Tick(elapsed);

    if (timing > 0 && session.TotalMillis >= nextTiming)
    {
        var slowdown = stretch.Elapsed.TotalSeconds / timing;
        var plants = allPlants(space);
        Console.WriteLine(
            $"timing t {session.TotalMillis / 1000} s: {stretch.Elapsed.TotalSeconds:F2} s real, {slowdown:F2}x real time; "
            + $"sabpoles {space.Population}{(space.IsFounding ? " (founding)" : space.IsDropping ? " (dropping)" : "")}, plants {plants.Count} ({plants.Count(plant => plant.IsGrowing)} growing, "
            + $"fresh area {plants.Sum(plant => plant.FreshArea):F0}), fertile area {space.Grid.FertileArea:F0}, energy {session.World.Balancing.Plenty:F2}x as plentiful, {session.World.Balancing.Standing:F2}x built up, growing {session.World.Balancing.Growth * 60:P1} a minute");

        if (slowdown > slowest)
        {
            Console.WriteLine($"*** stopped: {slowdown:F1}x slower than real time");
            outcome = "too-slow";
            break;
        }

        nextTiming += timing * 1000L;
        stretch.Restart();
    }

    // Dying out isn't the end, since founding starts again, but it's worth a line each time.
    if (space.Population == 0 && hadPopulation) Console.WriteLine($"*** died out at t {session.TotalMillis / 1000f:F1} s, tick {session.Ticks}");
    hadPopulation = space.Population > 0;

    var now = session.TotalMillis / 1000f;
    peakPopulation = int.Max(peakPopulation, space.Population);

    if (establishedAt is null && !space.IsFounding && session.History.MostSabpoles >= establishedPopulation)
    {
        establishedAt = now;
        Console.WriteLine($"*** established at t {now:F1} s");
    }

    if (establishedAt is not null) lowestEstablished = int.Min(lowestEstablished ?? int.MaxValue, space.Population);

    if (establishedAt is not null && refoundedAt is null && space.IsFounding)
    {
        refoundedAt = now;
        Console.WriteLine($"*** founding started again at t {now:F1} s, population {space.Population}");
        if (stopOnRefounding)
        {
            snapshots.Add(takeSnapshot(space, now, ref maxGeneration, snapshotCollisions, ref snapshotDeaths));
            break;
        }
    }

    if (session.TotalMillis >= nextSnapshot)
    {
        snapshots.Add(takeSnapshot(space, now, ref maxGeneration, snapshotCollisions, ref snapshotDeaths));
        nextSnapshot += snapshotEvery * 1000L;
    }

    if (saveEvery > 0 && session.TotalMillis >= nextSave)
    {
        saveOnTheWay();
        nextSave = session.TotalMillis + (saveEvery * 1000L);
    }

    if (session.TotalMillis < nextReport) continue;

    report(space, session, tally, deaths);

    // The handlers read the variables, not what they first held, so these start afresh.
    tally = new();
    deaths = [];
    nextReport += every * 1000L;
}

if (outcome != "too-slow")
{
    outcome = establishedAt is null ? "never-established"
        : refoundedAt is not null ? "refounded"
        : "survived";
}

Console.WriteLine($"*** outcome {outcome}, max generation {maxGeneration}");

if (savePath is not null) save(savePath);

if (resultPath is not null)
{
    var result = new
    {
        seed,
        genesis,
        seconds,
        simulatedSeconds = session.TotalMillis / 1000f,
        rules = changedRules,
        allRules = ruleValues(session.World),
        outcome,
        establishedAt,
        refoundedAt,
        maxGeneration,
        peakPopulation,
        lowestEstablished,
        finalPopulation = space.Population,
        snapshots,
    };

    File.AppendAllText(resultPath, JsonSerializer.Serialize(result) + Environment.NewLine);
}

Dictionary<string, float> ruleValues(World world) => rules.ToDictionary(pair => pair.Key, pair => pair.Value[world]);

void save(string path)
{
    // Beside it and then moved over it, so that being cut short halfway through never leaves half a file.
    var partPath = $"{path}.part";
    using (var part = File.Create(partPath))
    {
        session.Save(part);
    }

    File.Move(partPath, path, overwrite: true);
}

// Saves beside the final save, then deletes all but the most recent of those, including any from the run
// this one carries on from if it saves to the same place.
void saveOnTheWay()
{
    if (savePath is null) return;

    var folder = Path.GetDirectoryName(Path.GetFullPath(savePath))!;
    var name = Path.GetFileNameWithoutExtension(savePath);
    var extension = Path.GetExtension(savePath);

    save(Path.Combine(folder, $"{name}.t{session.TotalMillis / 1000}{extension}"));

    // Only what's named exactly as those are, since a pattern alone could match somebody else's file.
    bool isOnTheWay(FileInfo file)
        => file.Name.Length > name.Length + extension.Length + 2
            && file.Name.AsSpan(name.Length + 2, file.Name.Length - name.Length - extension.Length - 2).IndexOfAnyExceptInRange('0', '9') < 0;

    var old = new DirectoryInfo(folder)
        .EnumerateFiles($"{name}.t*{extension}")
        .Where(isOnTheWay)
        .OrderByDescending(file => file.LastWriteTimeUtc)
        .Skip(int.Max(1, keep))
        .ToList();

    foreach (var file in old) file.Delete();
}

int option(string name, int fallback)
    => textOption(name) is { } text && int.TryParse(text, out var value) ? value : fallback;

string? textOption(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

// The living population now: how many, the plants, whether the world is dropping nourishment or
// founding, and how many of each generation are alive; how fed, how ready to mate and how spread
// out they are; and what came of collisions, and how many died, since the last snapshot, which
// starts those counts afresh.
static object takeSnapshot(SabpolesSpace space, float now, ref int maxGeneration, Dictionary<Mating.Outcome, int> collisions, ref int deaths)
{
    var sabpoles = space.GameObjects.OfType<Sabpole>().ToList();
    var generations = sabpoles
        .GroupBy(sabpole => sabpole.Genome.Generation)
        .OrderBy(group => group.Key)
        .ToDictionary(group => $"{group.Key}", group => group.Count());

    if (sabpoles.Count > 0) maxGeneration = int.Max(maxGeneration, sabpoles.Max(sabpole => sabpole.Genome.Generation));

    // Centre to centre, the short way round the world.
    List<float> nearest =
    [
        .. sabpoles.Select(sabpole => sabpoles
            .Where(other => other != sabpole)
            .Select(other => SabpolesSpace.Offset(sabpole.Position, other.Position).Length())
            .DefaultIfEmpty(float.PositiveInfinity)
            .Min()),
    ];
    var finite = nearest.Where(float.IsFinite).Order().ToList();

    // How far classic founders see.
    const float sightRange = 40;

    var snapshot = new
    {
        t = now,
        population = sabpoles.Count,
        plants = space.Grid.Squares.Sum(square => square.Plants.Count),
        dropping = space.IsDropping,
        founding = space.IsFounding,
        foundersSpawned = space.FoundersSpawned,
        generations,
        meanEnergy = sabpoles.Count > 0 ? sabpoles.Average(sabpole => sabpole.EnergyFraction) : 0,
        adults = sabpoles.Count(sabpole => sabpole.IsAdult),
        // How many would try on average, if all of them bumped into somebody now.
        readyToFather = sabpoles.Sum(sabpole => sabpole.ReadinessToFather),
        readyToMother = sabpoles.Sum(sabpole => sabpole.ReadinessToMother),
        meanNearest = finite.Count > 0 ? finite.Average() : (float?)null,
        medianNearest = finite.Count > 0 ? finite[finite.Count / 2] : (float?)null,
        withinSight = nearest.Count(distance => distance < sightRange),
        collisions = Enum.GetValues<Mating.Outcome>().ToDictionary(outcome => $"{outcome}", collisions.GetValueOrDefault),
        deaths,
    };

    collisions.Clear();
    deaths = 0;

    return snapshot;
}

static void report(SabpolesSpace space, SabpolesSession session, CollisionTally tally, List<float> deaths)
{
    var sabpoles = space.GameObjects.OfType<Sabpole>().ToList();
    var plants = allPlants(space);

    Console.WriteLine();
    Console.WriteLine($"=== t {session.TotalMillis / 1000} s, tick {session.Ticks} ===");
    Console.WriteLine($"sabpoles {sabpoles.Count}, plants {plants.Count} ({plants.Count(plant => plant.IsGrowing)} growing, area {plants.Sum(plant => plant.Area):F0}, fresh area {plants.Sum(plant => plant.FreshArea):F0})");

    var deathAges = deaths.Count == 0 ? "" : $", age mean {deaths.Average():F0} s min {deaths.Min():F0} max {deaths.Max():F0}";
    Console.WriteLine($"deaths since last report {deaths.Count}{deathAges}");

    if (sabpoles.Count == 0) return;

    // How fertile the ground under them is, on average.
    Console.WriteLine($"fertility underfoot mean {sabpoles.Average(sabpole => space.Fertility(sabpole.Position)):F2}");

    var generations = sabpoles.Select(sabpole => sabpole.Genome.Generation).ToList();
    Console.WriteLine($"generation min {generations.Min()} mean {generations.Average():F1} max {generations.Max()}; age mean {sabpoles.Average(sabpole => sabpole.Age):F0} s");

    foreach (var trait in Genes.Traits)
    {
        traitLine(
            trait,
            [.. sabpoles.Select(sabpole => sabpole.Genome[trait])],
            [.. sabpoles.Select(sabpole => sabpole.Genome[Genes.DimorphismOf(trait)])]);
    }

    var eyeCounts = sabpoles.Select(sabpole => sabpole.Genome.Brain.Eyes.Length).ToList();
    var hiddenCounts = sabpoles.Select(sabpole => sabpole.Genome.Brain.Live(space.World).Hidden.Length).ToList();
    var connectionCounts = sabpoles.Select(sabpole => sabpole.Genome.Brain.Live(space.World).Connections.Length).ToList();
    Console.WriteLine(
        $"eyes min {eyeCounts.Min()} mean {eyeCounts.Average():F2} max {eyeCounts.Max()}; "
        + $"hidden neurons min {hiddenCounts.Min()} mean {hiddenCounts.Average():F2} max {hiddenCounts.Max()}; "
        + $"connections min {connectionCounts.Min()} mean {connectionCounts.Average():F2} max {connectionCounts.Max()}; every eye of every sabpole:");

    var eyes = sabpoles.SelectMany(sabpole => sabpole.Genome.Brain.Eyes).ToList();
    foreach (var trait in EyeGenes.Set.Traits)
    {
        traitLine(trait, [.. eyes.Select(eye => eye[trait])], [.. eyes.Select(eye => eye[EyeGenes.Set.DimorphismOf(trait)])]);
    }

    var cones = eyes.SelectMany(eye => eye.Cones).ToList();
    foreach (var trait in ConeGenes.Set.Traits)
    {
        traitLine(trait, [.. cones.Select(cone => cone[trait])], [.. cones.Select(cone => cone[ConeGenes.Set.DimorphismOf(trait)])]);
    }

    distances(space, sabpoles);
    tally.Print();
}

static List<Plant> allPlants(SabpolesSpace space) => [.. space.Grid.Squares.SelectMany(square => square.Plants)];

static void traitLine(GeneDescriptor trait, List<float> values, List<float> dimorphisms)
{
    // Such as an eye's, when nothing has eyes.
    if (values.Count == 0) return;

    var spread = trait.IsCircular ? circularSpread(values) : standardDeviation(values);
    var centre = trait.IsCircular ? circularMean(values) : values.Average();

    Console.WriteLine(
        $"  {trait.Name,-17} mean {centre,8:F3} sd {spread,7:F3} ({spread / (trait.IsCircular ? trait.Range / 2 : trait.Range):P1} of range)"
        + $"  min {values.Min(),8:F3} max {values.Max(),8:F3}   dimorphism mean {dimorphisms.Average():F2} sd {standardDeviation(dimorphisms):F2}");
}

static void distances(SabpolesSpace space, List<Sabpole> sabpoles)
{
    var seeds = sabpoles.Select(sabpole => sabpole.Brain.Seed()).ToList();
    List<float> total = [];
    List<float> infertility = [];
    List<float> scalar = [];
    List<float> brain = [];
    var pairs = 0;

    for (var i = 0; i < sabpoles.Count; i++)
    {
        for (var j = i + 1; j < sabpoles.Count; j++)
        {
            pairs++;

            var (a, b) = (sabpoles[i].Genome, sabpoles[j].Genome);
            var scalars = Genes.All.Select(gene => gene.NormalizedDifference(a[gene], b[gene])).ToList();
            var brains = seeds[i].Differences(space.World, seeds[j]).ToList();

            scalar.Add(scalars.Sum());
            brain.Add(brains.Sum());

            var distance = Genome.Distance(space.World, a, seeds[i], b, seeds[j]);
            total.Add(distance);

            // Whichever would do better as the mother.
            infertility.Add(float.Min(Mating.Infertility(a, distance), Mating.Infertility(b, distance)));
        }
    }

    if (pairs == 0) return;

    var incompatible = infertility.Count(chance => chance >= 0.5f);
    Console.WriteLine($"pair distance  total mean {total.Average():F4} max {total.Max():F4}   scalar mean {scalar.Average():F4} max {scalar.Max():F4}   brain mean {brain.Average():F4} max {brain.Max():F4}");
    Console.WriteLine($"  infertility chance mean {infertility.Average():P1}; incompatible pairs {incompatible} of {pairs}");
}

static float standardDeviation(List<float> values)
{
    var mean = values.Average();
    return float.Sqrt(values.Average(value => (value - mean) * (value - mean)));
}

static float circularMean(List<float> degrees)
{
    var (x, y) = (degrees.Average(d => float.Cos(float.DegreesToRadians(d))), degrees.Average(d => float.Sin(float.DegreesToRadians(d))));
    return (float.RadiansToDegrees(float.Atan2(y, x)) + 360) % 360;
}

static float circularSpread(List<float> degrees)
{
    var (x, y) = (degrees.Average(d => float.Cos(float.DegreesToRadians(d))), degrees.Average(d => float.Sin(float.DegreesToRadians(d))));
    var resultant = float.Min(1, float.Sqrt((x * x) + (y * y)));
    return float.RadiansToDegrees(float.Sqrt(-2 * float.Log(resultant)));
}

/// <summary>
/// What came of every collision between sabpoles in a stretch of time, and how what the fertility
/// symbol showed lined up with whether each one actually tried.
/// </summary>
internal sealed class CollisionTally
{
    private readonly Dictionary<Mating.Outcome, int> outcomes = [];

    // Readiness buckets, each with how many showed that readiness and how many of those tried.
    private static readonly float[] bucketTops = [0.5f, 0.8f, 0.9f, 0.95f, 0.99f, 1.01f];
    private readonly (int Shown, int Tried)[] father = new (int, int)[bucketTops.Length];
    private readonly (int Shown, int Tried)[] mother = new (int, int)[bucketTops.Length];

    private int bothLookFull;
    private int bothLookFullConceived;

    public void Add(SabpolesSpace.SabpoleCollision collision)
    {
        this.outcomes[collision.Outcome] = this.outcomes.GetValueOrDefault(collision.Outcome) + 1;

        foreach (var state in new[] { collision.FirstState, collision.SecondState })
        {
            Bucket(this.father, state.ReadinessToFather, state.TriesToFather);
            Bucket(this.mother, state.ReadinessToMother, state.TriesToMother);
        }

        if (Full(collision.FirstState) && Full(collision.SecondState))
        {
            this.bothLookFull++;
            if (collision.Outcome is Mating.Outcome.Conceived) this.bothLookFullConceived++;
        }
    }

    private static bool Full(Mating.State state) => state.ReadinessToFather >= 0.9f && state.ReadinessToMother >= 0.9f;

    private static void Bucket((int Shown, int Tried)[] buckets, float readiness, bool tried)
    {
        var index = Array.FindIndex(bucketTops, top => readiness < top);
        buckets[index] = (buckets[index].Shown + 1, buckets[index].Tried + (tried ? 1 : 0));
    }

    public void Print()
    {
        var total = this.outcomes.Values.Sum();
        Console.WriteLine($"collisions {total}: " + string.Join(", ", Enum.GetValues<Mating.Outcome>().Select(outcome => $"{outcome} {this.outcomes.GetValueOrDefault(outcome)}")));
        Console.WriteLine($"  both looked >=90% ready for both roles: {this.bothLookFull}, of which conceived {this.bothLookFullConceived}");
        Console.WriteLine("  readiness shown -> fraction that tried    father           mother");

        for (var i = 0; i < bucketTops.Length; i++)
        {
            var low = i == 0 ? 0 : bucketTops[i - 1];
            var label = i == bucketTops.Length - 1 ? ">= 0.99" : $"{low:F2}-{bucketTops[i]:F2}";
            Console.WriteLine($"    {label,-12} {Fraction(this.father[i]),28} {Fraction(this.mother[i]),16}");
        }
    }

    private static string Fraction((int Shown, int Tried) bucket)
        => bucket.Shown == 0 ? "-" : $"{bucket.Tried}/{bucket.Shown} ({(float)bucket.Tried / bucket.Shown:P0})";
}
