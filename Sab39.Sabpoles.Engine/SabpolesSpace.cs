using System.Numerics;

using Sab39.Sabric.Engine;
using Sab39.Sabric.Engine.Aether;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The arena: a pacman-unbounded topological donut, where leaving through any edge brings you back
/// in through the opposite one.
/// </summary>
public sealed class SabpolesSpace(GameSessionBase session) : AetherSpace(session)
{
    /// <summary>
    /// How big the arena is, with (0,0) at its top left corner and Y increasing downwards.
    /// </summary>
    /// <remarks>
    /// The UI takes its viewBox from here rather than the two of them agreeing by coincidence.
    /// </remarks>
    public static Vector2 WorldSize => new(300, 200);

    /// <summary>
    /// The way from one point to another, the short way round the wrapping world on each axis.
    /// </summary>
    public static Vector2 Offset(Vector2 from, Vector2 to)
    {
        var offset = to - from;

        return new(
            float.Ieee754Remainder(offset.X, WorldSize.X),
            float.Ieee754Remainder(offset.Y, WorldSize.Y));
    }

    public BrainEffect Brains => field ??= new();

    /// <summary>
    /// Fills the arena with a starting population and plants, and sets their brains running.
    /// </summary>
    public void Populate()
    {
        AddEffect(Brains);

        for (var i = 0; i < WorldRules.StartingPopulation; i++) Add(NewFounder());
        for (var i = 0; i < WorldRules.StartingPlantAttempts; i++) TrySpawnPlant(Randomness.NextBetween(WorldRules.SeedlingRadius, WorldRules.StartingPlantMaxRadius));
    }

    /// <summary>
    /// One of the starting population: all green, but otherwise much like the others, so that the
    /// founders are mostly fertile with each other. Part grown and part fed.
    /// </summary>
    private static Sabpole NewFounder()
    {
        var genome = Genome.Create(gene => gene switch
        {
            _ when gene == Genes.Hue => 120,
            _ when gene == Genes.AdultRadius => Randomness.NextBetween(3.5f, 4.5f),
            _ when gene == Genes.GrowthRate => Randomness.NextBetween(0.12f, 0.18f),
            _ when gene == Genes.EatingEfficiency => 8,
            _ when gene == Genes.MuscleStrength => WorldRules.FounderMuscleStrength,
            _ when gene == Genes.TailLength => WorldRules.FounderTailLength,
            _ when Genes.IsDimorphism(gene) => 0.5f,
            _ => throw new InvalidOperationException($"No founding value for {gene.Name}."),
        });

        var radius = genome.AdultRadius * Randomness.NextBetween(0.6f, 1);
        var energy = WorldRules.EnergyPerArea * Growth.Area(radius) * Randomness.NextBetween(0.5f, 1);

        return Swimming(new(genome, radius, energy) { Position = RandomPosition() });
    }

    private static Vector2 RandomPosition() => new Vector2(Randomness.NextSingle(), Randomness.NextSingle()) * WorldSize;

    /// <summary>
    /// Points a sabpole in a random direction, already moving the way the starting brain swims, so
    /// it doesn't have to get up to speed from a standstill.
    /// </summary>
    private static Sabpole Swimming(Sabpole sabpole)
    {
        var heading = Randomness.NextSingle() * float.Tau;

        sabpole.Rotation = heading;
        sabpole.Velocity = Heading(heading) * WorldRules.StartingSwimSpeed;

        return sabpole;
    }

    private static Vector2 Heading(float angle)
    {
        var (sin, cos) = float.SinCos(angle);
        return new(cos, sin);
    }

    /// <summary>
    /// Time owed to plant spawning that hasn't added up to a whole attempt yet, in attempts.
    /// </summary>
    private float spawnAttemptsDue;

    /// <summary>
    /// Time owed to plant growth that hasn't added up to a whole growth step yet, in seconds.
    /// </summary>
    private float plantGrowthDue;

    /// <summary>
    /// How often plants grow. Less often than every tick, because finding how much room each has
    /// means comparing it with every other plant.
    /// </summary>
    private const float PlantGrowthStepsPerSecond = 10;

    /// <remarks>
    /// After base, which is where the world steps and the objects are synced back out of it, so
    /// everything here works on settled state and can add and remove objects freely. What it writes
    /// is pushed to the bodies at the start of the next advance.
    /// </remarks>
    protected override void OnAdvance(long delta)
    {
        base.OnAdvance(delta);

        var seconds = delta / 1000f;

        // Snapshotted, because births and deaths change the list it came from.
        foreach (var sabpole in GameObjects.OfType<Sabpole>().ToList()) Live(sabpole, seconds);

        foreach (var plant in GameObjects.OfType<Plant>().Where(plant => plant.IsEaten).ToList()) Remove(plant);

        GrowPlants(seconds);
        SpawnPlants(seconds);
        if (countsCompatibility) CountCompatibility(seconds);

        foreach (var obj in GameObjects) obj.Position = Wrap(obj.Position);
    }

    private void Live(Sabpole sabpole, float seconds)
    {
        sabpole.Live(seconds);
        sabpole.Feed(TouchingPlants(sabpole), seconds);

        if (sabpole.IsDueToGiveBirth) Add(Born(sabpole, sabpole.GiveBirth()));

        if (sabpole.IsDead) Remove(sabpole);
    }

    /// <summary>
    /// The plants a sabpole is touching now, from its body's contacts.
    /// </summary>
    /// <remarks>
    /// Read straight off Aether rather than kept from collision and separation events, so there's
    /// no list of our own to fall out of step with the world.
    /// </remarks>
    private static List<Plant> TouchingPlants(Sabpole sabpole)
    {
        List<Plant> plants = [];

        for (var edge = sabpole.Body.ContactList; edge is not null; edge = edge.Next)
        {
            if (edge.Contact.IsTouching && edge.Other.Tag is Plant { IsAttached: true, IsEaten: false } plant) plants.Add(plant);
        }

        return plants;
    }

    /// <summary>
    /// Places a newborn just behind its mother, swimming off in a direction of its own.
    /// </summary>
    private static Sabpole Born(Sabpole mother, Sabpole child)
    {
        child.Position = mother.Position - (Heading(mother.Rotation) * (mother.Radius + child.Radius));
        return Swimming(child);
    }

    /// <summary>
    /// Grows every plant that is still growing, at <see cref="PlantGrowthStepsPerSecond"/>.
    /// </summary>
    private void GrowPlants(float seconds)
    {
        const float stepLength = 1 / PlantGrowthStepsPerSecond;

        this.plantGrowthDue += seconds;
        if (this.plantGrowthDue < stepLength) return;

        var plants = GameObjects.OfType<Plant>().ToList();
        foreach (var plant in plants.Where(plant => plant.IsGrowing)) plant.Grow(this.plantGrowthDue, Room(plant.Position, plants, plant));

        this.plantGrowthDue = 0;
    }

    /// <summary>
    /// How big a plant at <paramref name="position"/> could be before it touched any of
    /// <paramref name="plants"/> other than <paramref name="self"/>: zero or less if it is already
    /// inside one.
    /// </summary>
    private static float Room(Vector2 position, IEnumerable<Plant> plants, Plant? self = null)
    {
        var room = float.PositiveInfinity;

        foreach (var other in plants)
        {
            if (other != self) room = float.Min(room, Offset(position, other.Position).Length() - other.Radius);
        }

        return room;
    }

    private void SpawnPlants(float seconds)
    {
        this.spawnAttemptsDue += WorldRules.PlantSpawnAttemptsPerSecond * seconds;

        while (this.spawnAttemptsDue >= 1)
        {
            TrySpawnPlant(WorldRules.SeedlingRadius);
            this.spawnAttemptsDue--;
        }
    }

    /// <summary>
    /// Tries to spawn a plant somewhere at random: nothing happens if a plant is already there.
    /// Otherwise it is as big as <paramref name="radius"/>, or as big as it has room for if that's
    /// less.
    /// </summary>
    private void TrySpawnPlant(float radius)
    {
        var position = RandomPosition();

        var room = Room(position, GameObjects.OfType<Plant>());
        if (room <= 0) return;

        Add(new Plant(float.Min(radius, room)) { Position = position });
    }

    /// <summary>
    /// Whether every sabpole's incompatible count is kept up to date, for showing above it.
    /// </summary>
    /// <remarks>
    /// Off: comparing every pair, brains and all, is expensive, and the probe reports the same
    /// thing for the population as a whole. Left switchable for when it's wanted on screen again.
    /// </remarks>
    private static bool countsCompatibility => false;

    /// <summary>
    /// Time since every sabpole's incompatible count was last refreshed, in seconds.
    /// </summary>
    private float sinceCompatibilityCounted = float.PositiveInfinity;

    /// <summary>
    /// How often incompatible counts are refreshed. Rarely, because it compares every sabpole with
    /// every other, brain and all.
    /// </summary>
    private const float CompatibilityCountInterval = 1;

    /// <summary>
    /// Counts, for every sabpole, how many others it isn't more likely than not to be fertile
    /// with, by the brains each would pass on now.
    /// </summary>
    private void CountCompatibility(float seconds)
    {
        this.sinceCompatibilityCounted += seconds;
        if (this.sinceCompatibilityCounted < CompatibilityCountInterval) return;

        this.sinceCompatibilityCounted = 0;

        var sabpoles = GameObjects.OfType<Sabpole>().Select(sabpole => (Sabpole: sabpole, Seed: sabpole.Brain.Seed())).ToList();
        var counts = new int[sabpoles.Count];

        for (var i = 0; i < sabpoles.Count; i++)
        {
            for (var j = i + 1; j < sabpoles.Count; j++)
            {
                var (first, firstSeed) = sabpoles[i];
                var (second, secondSeed) = sabpoles[j];
                if (Mating.Infertility(first.Genome, firstSeed, second.Genome, secondSeed) < 0.5f) continue;

                counts[i]++;
                counts[j]++;
            }
        }

        for (var i = 0; i < sabpoles.Count; i++) sabpoles[i].Sabpole.IncompatibleCount = counts[i];
    }

    /// <remarks>
    /// Guarded on IsAttached because an earlier collision in the same advance may already have
    /// taken a sabpole out.
    /// </remarks>
    protected override void OnCollision(CollisionInfo collision)
    {
        if (!collision.First.IsAttached || !collision.Second.IsAttached) return;

        if (collision is not { First: Sabpole first, Second: Sabpole second }) return;

        // Taken before the attempt, which changes energy and cooldown.
        var states = Collided is null ? default : (Mating.State.Of(first), Mating.State.Of(second));
        var outcome = Mating.Attempt(first, second);

        Collided?.Invoke(this, new(first, states.Item1!, second, states.Item2!, outcome));
    }

    /// <summary>
    /// What happened when two sabpoles bumped into each other: how ready each was, and what came of
    /// it.
    /// </summary>
    public sealed record SabpoleCollision(Sabpole First, Mating.State FirstState, Sabpole Second, Mating.State SecondState, Mating.Outcome Outcome);

    /// <summary>
    /// Raised for every collision between two sabpoles, after any mating it led to. Nothing in the
    /// simulation listens: it's for watching from outside.
    /// </summary>
    public event EventHandler<SabpoleCollision>? Collided;

    private static Vector2 Wrap(Vector2 position)
        => new(Wrap(position.X, WorldSize.X), Wrap(position.Y, WorldSize.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
