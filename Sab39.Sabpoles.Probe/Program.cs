using System.Globalization;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Engine.Brains;

// Runs the simulation headlessly from a seed, ticked exactly as the browser's clock ticks it, and
// reports on it as it goes. Same seed, same tick: same world as a visual run.
//
//   Sab39.Sabpoles.Probe [--seed N] [--seconds S] [--every R]

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var seed = option("--seed", 1);
var seconds = option("--seconds", 600);
var every = option("--every", 60);

const long tickMillis = 4;

SabpolesSession session = new(seed);
session.Init();

var space = session.CurrentSpace;
CollisionTally tally = new();
space.Collided += (_, collision) => tally.Add(collision);

Console.WriteLine($"seed {seed}, {seconds} s, reporting every {every} s");

long elapsed = 0;
var nextReport = (long)every * 1000;

// The session's own time starts at the first tick, which is one step in.
while (session.Ticks == 0 || session.TotalMillis < (long)seconds * 1000)
{
    // Exactly what GameClock does per step: a fixed 4 ms, whatever real time it took.
    elapsed += tickMillis;
    session.Tick(elapsed);

    if (session.TotalMillis < nextReport) continue;

    report(space, session, tally);

    // The handler reads the variable, not the tally it first held, so this starts a fresh one.
    tally = new();
    nextReport += every * 1000L;
}

int option(string name, int fallback)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value) ? value : fallback;
}

static void report(SabpolesSpace space, SabpolesSession session, CollisionTally tally)
{
    var sabpoles = space.GameObjects.OfType<Sabpole>().ToList();
    var plants = space.GameObjects.OfType<Plant>().ToList();

    Console.WriteLine();
    Console.WriteLine($"=== t {session.TotalMillis / 1000} s, tick {session.Ticks} ===");
    Console.WriteLine($"sabpoles {sabpoles.Count}, plants {plants.Count} ({plants.Count(plant => plant.IsGrowing)} growing, area {plants.Sum(plant => plant.Area):F0})");

    if (sabpoles.Count == 0) return;

    var generations = sabpoles.Select(sabpole => sabpole.Genome.Generation).ToList();
    Console.WriteLine($"generation min {generations.Min()} mean {generations.Average():F1} max {generations.Max()}; age mean {sabpoles.Average(sabpole => sabpole.Age):F0} s");

    foreach (var trait in Genes.Traits)
    {
        var values = sabpoles.Select(sabpole => sabpole.Genome[trait]).ToList();
        var dimorphisms = sabpoles.Select(sabpole => sabpole.Genome[Genes.DimorphismOf(trait)]).ToList();

        var spread = trait.IsCircular ? circularSpread(values) : standardDeviation(values);
        var centre = trait.IsCircular ? circularMean(values) : values.Average();

        Console.WriteLine(
            $"  {trait.Name,-17} mean {centre,8:F3} sd {spread,7:F3} ({spread / (trait.IsCircular ? trait.Range / 2 : trait.Range):P1} of range)"
            + $"  min {values.Min(),8:F3} max {values.Max(),8:F3}   dimorphism mean {dimorphisms.Average():F2} sd {standardDeviation(dimorphisms):F2}");
    }

    distances(sabpoles);
    tally.Print();
}

static void distances(List<Sabpole> sabpoles)
{
    var seeds = sabpoles.Select(sabpole => sabpole.Brain.Seed()).ToList();
    List<float> total = [];
    List<float> scalar = [];
    List<float> brain = [];

    for (var i = 0; i < sabpoles.Count; i++)
    {
        for (var j = i + 1; j < sabpoles.Count; j++)
        {
            var (a, b) = (sabpoles[i].Genome, sabpoles[j].Genome);
            var scalars = Genes.All.Select(gene => gene.NormalizedDifference(a[gene], b[gene])).ToList();
            var brains = seeds[i].Differences(seeds[j]).ToList();

            scalar.Add(scalars.Average());
            brain.Add(brains.Average());
            total.Add(Genome.Distance(a, seeds[i], b, seeds[j]));
        }
    }

    if (total.Count == 0) return;

    var incompatible = total.Count(distance => distance * WorldRules.InfertilityPerDistance >= 0.5f);
    Console.WriteLine($"pair distance  total mean {total.Average():F4} max {total.Max():F4}   scalar mean {scalar.Average():F4} max {scalar.Max():F4}   brain mean {brain.Average():F4} max {brain.Max():F4}");
    Console.WriteLine($"  infertility chance mean {total.Average() * WorldRules.InfertilityPerDistance:P1}; incompatible pairs {incompatible} of {total.Count}");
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
