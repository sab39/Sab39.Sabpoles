using System.Numerics;

using Sab39.Sabric.Engine;
using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The arena: a pacman-unbounded topological donut, where leaving through any edge brings you back
/// in through the opposite one.
/// </summary>
/// <remarks>
/// Its own physics, such as it is: sabpoles swim against the water's drag and bounce off each other
/// as circles, measured the short way round the world. Everything that needs finding by where it
/// is goes through <see cref="Grid"/>.
/// </remarks>
public sealed class SabpolesSpace(SabpolesSession session) : GameSpaceBase<SabpolesObjectBase>(session)
{
    /// <summary>
    /// How big the arena is, with (0,0) at its top left corner and Y increasing downwards.
    /// </summary>
    /// <remarks>
    /// Much bigger than a screen. The UI looks at it through a camera that pans and zooms.
    /// </remarks>
    public static Vector2 WorldSize => new(900, 600);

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

    public static Vector2 Wrap(Vector2 position)
        => new(Wrap(position.X, WorldSize.X), Wrap(position.Y, WorldSize.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrap(float value, float size) => ((value % size) + size) % size;

    /// <summary>
    /// The world's squares: its plants, where its sabpoles are, and its nourishment.
    /// </summary>
    public WorldGrid Grid { get; } = new(session.World);

    /// <summary>
    /// How the water is moving.
    /// </summary>
    public Currents Currents => field ??= new(World, Grid, this.seed);

    private readonly int seed = session.Seed;

    /// <summary>
    /// What everything here has in common: its rules and random numbers.
    /// </summary>
    public World World { get; } = session.World;

    // Saving.

    /// <summary>
    /// The world as it is now. The sabpoles are themselves rather than copies, so it has to be
    /// written before the next tick.
    /// </summary>
    internal SavedWorld ToSaved()
    {
        var sabpoles = GameObjects.OfType<Sabpole>().ToList();
        var ids = sabpoles.ToDictionary(sabpole => sabpole.Serial, sabpole => sabpole.Id);

        // A pair can still be down as touching if one has just died, but then they never touch again.
        var pairs = this.touching.Where(pair => ids.ContainsKey(pair.Item1) && ids.ContainsKey(pair.Item2)).Order();

        WorldFile world = new(
            Files.Format,
            this.seed,
            new(SeededRandom.Algorithm, World.Randomness.State),
            Session.Ticks,
            Session.TotalMillis,
            Files.FromVector(WorldSize),
            World.RuleValues,
            this.nextSerial,
            new(IsDropping, IsFounding, this.sinceBatch, this.untilDrop),
            new(this.plantStepDue, this.spawnAttemptsDue),
            [.. Grid.Squares.Select(square => square.Nourishment)],
            [.. Grid.Squares.SelectMany(square => square.Plants).Select(plant => plant.ToFile())],
            [.. sabpoles.Select(sabpole => sabpole.Id)],
            [.. pairs.Select(pair => new[] { ids[pair.Item1], ids[pair.Item2] })],
            World.Balancing.ToFile());

        return new(world, World, sabpoles);
    }

    /// <summary>
    /// Sets the world up as it was when it was saved, which for a new one is empty, to be nourished
    /// and founded as it runs.
    /// </summary>
    /// <remarks>
    /// Serials start again from zero, since only their order matters, but the next to be given out
    /// carries on from where it was, since IDs come from it.
    /// </remarks>
    internal void Restore(SavedWorld saved)
    {
        var world = saved.File;

        foreach (var (i, nourishment) in (world.Nourishment ?? []).Index()) Grid.Squares[i].Nourishment = nourishment;
        foreach (var plant in world.Plants ?? []) Grid.AddPlant(Plant.FromFile(World, plant));

        foreach (var sabpole in saved.Sabpoles)
        {
            sabpole.Serial = this.nextSerial++;
            Add(sabpole);
            Population++;
        }

        this.nextSerial = long.Max(this.nextSerial, world.Born);

        var serials = saved.Sabpoles.ToDictionary(sabpole => sabpole.Id, sabpole => sabpole.Serial);
        foreach (var pair in world.Touching ?? [])
        {
            if (!serials.TryGetValue(pair[0], out var first) || !serials.TryGetValue(pair[1], out var second)) continue;

            this.touching.Add((long.Min(first, second), long.Max(first, second)));
        }

        if (world.Founding is { } founding)
        {
            (IsDropping, IsFounding) = (founding.IsDropping, founding.IsFounding);
            (this.sinceBatch, this.untilDrop) = (founding.SinceBatch, founding.UntilDrop);
        }

        if (world.Balancing is { } balancing) World.Balancing.Restore(balancing);
        if (world.Due is { } due) (this.plantStepDue, this.spawnAttemptsDue) = (due.PlantStep, due.Seedlings);
    }

    /// <remarks>
    /// In order: think and swim, bump into each other, live, eat, give birth and die; then, ten times
    /// a second, grow, wither and sprout plants, fade and spread nourishment, found, and balance the population.
    /// </remarks>
    protected override void OnAdvance(long delta)
    {
        var seconds = delta / 1000f;

        Currents.Update(Session.TotalMillis);

        // Snapshotted, because births and deaths change the list it came from.
        var sabpoles = GameObjects.OfType<Sabpole>().ToList();

        Grid.FileSabpoles(sabpoles);
        foreach (var sabpole in sabpoles) Swim(sabpole, seconds);

        Grid.FileSabpoles(sabpoles);
        Collide(sabpoles);

        foreach (var sabpole in sabpoles) Live(sabpole, seconds);

        StepPlants(seconds);
        if (countsCompatibility) CountCompatibility(seconds);

        Grid.AnnounceChanges();
    }

    // Swimming.

    /// <summary>
    /// Thinks, if a brain step is due, then swims: thrust along the way it faces and turning push
    /// it, the tail swings it to face the way it's moving through the water, and the water drags
    /// against both, taking it along with the current unless it's holding still.
    /// </summary>
    /// <remarks>
    /// Drag as Box2D and Aether apply it, dividing by one plus drag times the step, so movement
    /// feels as it did when Aether ran it.
    /// </remarks>
    private void Swim(Sabpole sabpole, float seconds)
    {
        sabpole.Think(seconds, Grid);

        var facing = Heading(sabpole.Rotation);

        var drift = Currents.Drift(sabpole.Position, sabpole.Mass);

        var velocity = sabpole.Velocity + (((facing * sabpole.SwimAcceleration) + (drift * World.Rules.WaterDrag)) * seconds);
        sabpole.Velocity = sabpole.Hold(velocity / (1 + (seconds * World.Rules.WaterDrag)), seconds);

        var turning = sabpole.PushTurning(sabpole.AngularVelocity) + (sabpole.TailStability * SidewaysSpeed(facing, sabpole.Velocity - drift));
        sabpole.AngularVelocity = (sabpole.AngularVelocity + (turning * seconds)) / (1 + (seconds * World.Rules.TurnDrag));

        sabpole.Position = Wrap(sabpole.Position + (sabpole.Velocity * seconds));
        sabpole.Rotation = float.Ieee754Remainder(sabpole.Rotation + (sabpole.AngularVelocity * seconds), float.Tau);
    }

    /// <summary>
    /// How fast it is moving sideways, signed by which side: what the tail dragging behind works
    /// on to swing the head round to face the way it is moving.
    /// </summary>
    /// <remarks>
    /// The cross product of facing and velocity, so the tail turns it towards the motion, harder
    /// the faster and the further off-line it is, and not at all when it's already facing the way
    /// it's going.
    /// </remarks>
    private static float SidewaysSpeed(Vector2 facing, Vector2 velocity)
        => (facing.X * velocity.Y) - (facing.Y * velocity.X);

    private static Vector2 Heading(float angle)
    {
        var (sin, cos) = float.SinCos(angle);
        return new(cos, sin);
    }

    // Bumping into each other.

    /// <summary>
    /// The pairs touching as of the last tick, by serial, to tell when two start touching.
    /// </summary>
    private HashSet<(long, long)> touching = [];
    private HashSet<(long, long)> stillTouching = [];

    /// <summary>
    /// Pushes every overlapping pair of sabpoles apart and bounces them off each other, perfectly
    /// elastically and without friction, so a glancing blow doesn't spin either. A pair that has
    /// only just started touching gets its chance to mate.
    /// </summary>
    private void Collide(List<Sabpole> sabpoles)
    {
        List<(Sabpole, Sabpole)> met = [];

        foreach (var first in sabpoles)
        {
            foreach (var second in Grid.SabpolesNear(first.Position, first.Radius + Grid.LargestSabpoleRadius))
            {
                if (second.Serial <= first.Serial) continue;

                var offset = Offset(first.Position, second.Position);
                var distance = offset.Length();
                var reach = first.Radius + second.Radius;
                if (distance >= reach) continue;

                var normal = distance > 0 ? offset / distance : Vector2.UnitX;
                var (firstShare, secondShare) = Shares(first, second);

                var overlap = reach - distance;
                first.Position = Wrap(first.Position - (normal * overlap * firstShare));
                second.Position = Wrap(second.Position + (normal * overlap * secondShare));

                var closing = Vector2.Dot(second.Velocity - first.Velocity, normal);
                if (closing < 0)
                {
                    // Elastic: each takes back twice its share of the closing speed.
                    first.Velocity += normal * (2 * closing * firstShare);
                    second.Velocity -= normal * (2 * closing * secondShare);
                }

                var pair = (first.Serial, second.Serial);
                this.stillTouching.Add(pair);
                if (!this.touching.Contains(pair)) met.Add((first, second));
            }
        }

        (this.touching, this.stillTouching) = (this.stillTouching, this.touching);
        this.stillTouching.Clear();

        foreach (var (first, second) in met) Meet(first, second);
    }

    /// <summary>
    /// How much of a push between two sabpoles each takes: the lighter the more.
    /// </summary>
    private static (float First, float Second) Shares(Sabpole first, Sabpole second)
    {
        var total = first.Mass + second.Mass;
        return (second.Mass / total, first.Mass / total);
    }

    /// <summary>
    /// Two sabpoles have just bumped into each other: each might try to mate, which pushes them
    /// apart, much harder if nothing came of it.
    /// </summary>
    /// <remarks>
    /// So that two that keep failing don't stay together to keep trying.
    /// </remarks>
    private void Meet(Sabpole first, Sabpole second)
    {
        first.NoteBump();
        second.NoteBump();

        var (outcome, firstState, secondState) = Mating.Attempt(first, second);

        var push = outcome switch
        {
            Mating.Outcome.NeitherTried => 0,
            Mating.Outcome.Conceived => World.Rules.MatingPush,
            _ => World.Rules.FailedMatingPush,
        };
        if (push > 0) PushApart(first, second, push);

        Collided?.Invoke(this, new(first, firstState, second, secondState, outcome));
    }

    /// <summary>
    /// Sends two sabpoles away from each other this much faster, the lighter the more.
    /// </summary>
    private static void PushApart(Sabpole first, Sabpole second, float speed)
    {
        var offset = Offset(first.Position, second.Position);
        var normal = offset == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(offset);
        var (firstShare, secondShare) = Shares(first, second);

        first.Velocity -= normal * (speed * firstShare);
        second.Velocity += normal * (speed * secondShare);
    }

    /// <summary>
    /// What happened when two sabpoles bumped into each other: how ready each was, and what came of
    /// it.
    /// </summary>
    public sealed record SabpoleCollision(Sabpole First, Mating.State FirstState, Sabpole Second, Mating.State SecondState, Mating.Outcome Outcome);

    /// <summary>
    /// Raised for every time two sabpoles start touching, after any mating it led to. Nothing in the
    /// simulation listens: it's for watching from outside.
    /// </summary>
    public event EventHandler<SabpoleCollision>? Collided;

    // Living.

    private void Live(Sabpole sabpole, float seconds)
    {
        sabpole.Live(seconds);

        var touched = TouchingPlants(sabpole);
        var eaten = sabpole.Feed(touched, seconds);
        Grid.Enrich(sabpole.Position, (World.Rules.EatenNourishmentPerArea * eaten) + (World.Rules.PresenceNourishmentPerArea * sabpole.Area * seconds));

        if (eaten > 0)
        {
            foreach (var plant in touched)
            {
                Grid.NoteEaten(plant);
                if (plant.IsGone) Grid.RemovePlant(plant);
            }
        }

        if (sabpole.IsDueToGiveBirth)
        {
            var (child, lost) = sabpole.GiveBirth();
            AddSabpole(Born(sabpole, child));
            Births++;

            // As much as a plant holding that much energy would leave by dying.
            Grid.Enrich(sabpole.Position, World.Rules.DyingNourishmentPerArea * lost / World.Rules.PlantEnergyPerArea);
        }

        if (!sabpole.IsDead) return;

        Grid.Enrich(sabpole.Position, World.Rules.DeathNourishmentPerArea * sabpole.Area);
        Remove(sabpole);
        Population--;
        Deaths++;
        Died?.Invoke(this, sabpole);
    }

    /// <summary>
    /// Raised when a sabpole dies, after it has left the world. Nothing in the simulation listens:
    /// it's for watching from outside.
    /// </summary>
    public event EventHandler<Sabpole>? Died;

    /// <summary>
    /// How many sabpoles are alive: kept as they're born and die, rather than counted.
    /// </summary>
    public int Population { get; private set; }

    /// <summary>
    /// How many sabpoles have been born since the world started or was loaded, not counting founders: see
    /// <see cref="FoundersSpawned"/>. Nothing in the simulation reads it: it's for watching from outside.
    /// </summary>
    public int Births { get; private set; }

    /// <summary>
    /// How many sabpoles have died since the world started or was loaded, founders included, for watching from
    /// outside too.
    /// </summary>
    public int Deaths { get; private set; }

    private long nextSerial;

    private void AddSabpole(Sabpole sabpole)
    {
        sabpole.Serial = this.nextSerial++;
        sabpole.Id = SabpoleIds.Create(this.seed, sabpole.Serial);
        Add(sabpole);
        Population++;
    }

    /// <summary>
    /// The plants a sabpole is touching now, the short way round the wrapping world.
    /// </summary>
    private List<Plant> TouchingPlants(Sabpole sabpole)
        => [.. Grid.PlantsNear(sabpole.Position, sabpole.Radius + Grid.LargestPlantRadius).Where(plant => Offset(sabpole.Position, plant.Position).Length() < sabpole.Radius + plant.Radius)];

    /// <summary>
    /// Places a newborn just behind its mother, swimming off within a quarter turn of the way she
    /// faces, which is likelier to be along food than away from it.
    /// </summary>
    private Sabpole Born(Sabpole mother, Sabpole child)
    {
        child.Position = Wrap(mother.Position - (Heading(mother.Rotation) * (mother.Radius + child.Radius)));
        return Swimming(child, mother.Rotation);
    }

    /// <summary>
    /// Points a sabpole within a quarter turn either side of <paramref name="towards"/>, already
    /// moving the way the starting brain swims, so it doesn't have to get up to speed from a
    /// standstill.
    /// </summary>
    private Sabpole Swimming(Sabpole sabpole, float towards)
    {
        var heading = towards + World.Randomness.NextBetween(-float.Pi / 2, float.Pi / 2);

        sabpole.Rotation = heading;
        sabpole.Velocity = Heading(heading) * World.Rules.StartingSwimSpeed;

        return sabpole;
    }

    // Plants and nourishment.

    /// <summary>
    /// Time owed to the plant step that hasn't added up to a whole step yet, in seconds.
    /// </summary>
    private float plantStepDue;

    /// <summary>
    /// How often plants grow and wither, seedlings sprout, nourishment fades and spreads, and the
    /// world founds. Less often than every tick, since none of it needs to be finer than this.
    /// </summary>
    private const float PlantStepsPerSecond = 10;

    private void StepPlants(float seconds)
    {
        const float stepLength = 1 / PlantStepsPerSecond;

        this.plantStepDue += seconds;
        if (this.plantStepDue < stepLength) return;

        var step = this.plantStepDue;
        this.plantStepDue = 0;

        List<Plant> gone = [];
        foreach (var square in Grid.Squares)
        {
            foreach (var plant in square.Plants)
            {
                if (plant.IsGrowing) Grow(plant, step); else Wither(plant, step);
                if (plant.IsGone) gone.Add(plant);
            }
        }

        foreach (var plant in gone) Grid.RemovePlant(plant);

        Grid.UpdateLargestPlantRadius();
        Grid.CarryNourishment(Currents, step);
        Grid.StepNourishment(step);
        SpawnSeedlings(step);
        Found(step);
        Balance(step);
    }

    // How many had been born and died when the population was last balanced.
    private int birthsBalanced;
    private int deathsBalanced;

    private void Balance(float seconds)
    {
        World.Balancing.Update(World.Rules, Population, Births - this.birthsBalanced - (Deaths - this.deathsBalanced), IsFounding, seconds);
        (this.birthsBalanced, this.deathsBalanced) = (Births, Deaths);
    }

    /// <summary>
    /// Grows a plant as far as it has room to, and pays the ground under it for the growth: dearer
    /// the bigger it already is. Ground that can't pay stops it growing for good.
    /// </summary>
    private void Grow(Plant plant, float seconds)
    {
        // Room only matters as far as it could grow this step, so that's as far as to look.
        var room = Room(plant.Position, plant.RadiusAfterGrowing(seconds) + 1, plant);
        var gained = plant.Grow(seconds, room);
        if (gained <= 0) return;

        Grid.NotePlantGrowth(plant);
        Grid.NoteChanged(plant);

        var cost = World.Rules.GrowthNourishmentPerArea * (1 + (plant.Area / World.Rules.GrowthCostDoublingArea)) * gained;
        if (Grid.Deplete(plant.Position, cost) < cost) plant.StopGrowing();
    }

    /// <summary>
    /// Lets a dying plant die a little more, giving back nourishment to the ground under it as it
    /// goes.
    /// </summary>
    private void Wither(Plant plant, float seconds)
    {
        var lost = plant.Wither(seconds);
        if (lost <= 0) return;

        Grid.Enrich(plant.Position, World.Rules.DyingNourishmentPerArea * plant.Area * lost);
        Grid.NoteChanged(plant);
    }

    /// <summary>
    /// How big a plant at <paramref name="position"/> could be before it touched any plant other
    /// than <paramref name="self"/>, up to <paramref name="limit"/>: zero or less if it is already
    /// inside one.
    /// </summary>
    private float Room(Vector2 position, float limit, Plant? self = null)
    {
        var room = limit;

        foreach (var other in Grid.PlantsNear(position, limit + Grid.LargestPlantRadius))
        {
            if (other != self) room = float.Min(room, Offset(position, other.Position).Length() - other.Radius);
        }

        return room;
    }

    private float spawnAttemptsDue;

    /// <summary>
    /// Sprouts seedlings in fertile ground, wherever it is, whether or not any plant is near: as many
    /// tries as there is fertile ground, and fewer as the world fills towards
    /// <see cref="WorldRules.PlantCap"/>.
    /// </summary>
    private void SpawnSeedlings(float seconds)
    {
        var fullness = float.Min(1, Grid.PlantCount / (float)World.Rules.PlantCap);

        this.spawnAttemptsDue += World.Rules.SeedlingsPerFertileArea * Grid.FertileArea * (1 - (fullness * fullness)) * seconds;
        while (this.spawnAttemptsDue >= 1)
        {
            TrySpawnSeedling();
            this.spawnAttemptsDue--;
        }
    }

    /// <summary>
    /// Tries at a seedling somewhere picked in proportion to how fertile the ground is. It takes
    /// root as often as the ground there isn't crowded, and only if there's no plant already there
    /// and the ground can spare its nourishment with some over for it to grow on - which it then
    /// uses up.
    /// </summary>
    private void TrySpawnSeedling()
    {
        if (Grid.RandomFertilePoint() is not { } position) return;
        if (!World.Randomness.Chance(Uncrowded(position))) return;
        if (Grid.At(position).Nourishment < World.Rules.SeedlingNourishment + World.Rules.SeedlingReserve) return;

        var room = Room(position, World.Rules.SeedlingRadius);
        if (room <= 0) return;

        Grid.AddPlant(new(World, position, room));
        Grid.Deplete(position, World.Rules.SeedlingNourishment);
    }

    /// <summary>
    /// How fertile the ground is at <paramref name="position"/>, from 0 to 1: how nourished it is -
    /// but crowded ground isn't fertile at all, so even nourished ground can't fill up without limit.
    /// </summary>
    public float Fertility(Vector2 position) => Grid.FertilityAt(position) * Uncrowded(position);

    /// <summary>
    /// How far the plants near <paramref name="position"/> leave room for a seedling, from 0 to 1:
    /// fewer for more plants within <see cref="WorldRules.CrowdingReach"/>, squared, so the best
    /// ground has none right on top of it.
    /// </summary>
    private float Uncrowded(Vector2 position)
    {
        var crowdingReach = World.Rules.CrowdingReach * World.Rules.CrowdingReach;
        var crowding = Grid.PlantsNear(position, World.Rules.CrowdingReach).Count(plant => Offset(position, plant.Position).LengthSquared() <= crowdingReach);
        var room = 1 - float.Min(1, crowding / World.Rules.FullyCrowdedNeighbours);

        return room * room;
    }

    // Founding.

    /// <summary>
    /// Whether drops of nourishment are landing: from the start until the population reaches
    /// <see cref="WorldRules.StartingPopulation"/>, and again whenever it falls below
    /// <see cref="WorldRules.RenourishingPopulation"/>, until it's back. Or if
    /// <see cref="WorldRules.FoundingFades"/>, whenever any are at all.
    /// </summary>
    public bool IsDropping { get; private set; } = true;

    /// <summary>
    /// Whether founders are being spawned: from the start until the population reaches
    /// <see cref="WorldRules.StartingPopulation"/>, and again whenever it falls below
    /// <see cref="WorldRules.RefoundingPopulation"/>, until it's back. Or if
    /// <see cref="WorldRules.FoundingFades"/>, whenever any are at all.
    /// </summary>
    public bool IsFounding { get; private set; } = true;

    /// <summary>
    /// How many founders have been spawned since the world started or was loaded. Nothing in the simulation
    /// reads it: it's for watching from outside.
    /// </summary>
    public int FoundersSpawned { get; private set; }

    /// <summary>
    /// How fast something that fades comes at this population, from 1 for its full rate to 0 for not at all.
    /// </summary>
    private float Faded(int fullPopulation, int noPopulation)
        => float.Clamp((float)(noPopulation - Population) / int.Max(1, noPopulation - fullPopulation), 0, 1);

    // Both starting due, so the first drop lands at once.
    private float untilDrop;
    private float sinceBatch = session.World.Rules.FounderBatchInterval;

    /// <summary>
    /// While the world needs it: drops nourishment somewhere now and then, and spawns a batch of
    /// founders into a thicket once there's one that can feed them.
    /// </summary>
    private void Found(float seconds)
    {
        var (droppingRate, foundingRate) = (1f, 1f);

        if (World.Rules.FoundingFades)
        {
            droppingRate = Faded(World.Rules.FullDroppingPopulation, World.Rules.NoDroppingPopulation);
            foundingRate = Faded(World.Rules.FullFoundingPopulation, World.Rules.NoFoundingPopulation);
            (IsDropping, IsFounding) = (droppingRate > 0, foundingRate > 0);
        }
        else
        {
            if (Population >= World.Rules.StartingPopulation) (IsDropping, IsFounding) = (false, false);
            if (Population < World.Rules.RenourishingPopulation) IsDropping = true;
            if (Population < World.Rules.RefoundingPopulation) IsFounding = true;
        }

        if (IsDropping)
        {
            this.untilDrop -= seconds * droppingRate;
            if (this.untilDrop <= 0)
            {
                DropNourishment(new Vector2(World.Randomness.NextSingle(), World.Randomness.NextSingle()) * WorldSize);
                this.untilDrop = World.Randomness.NextBetween(World.Rules.NourishmentDropMinInterval, World.Rules.NourishmentDropMaxInterval);
            }
        }

        if (!IsFounding) return;

        this.sinceBatch += seconds * foundingRate;
        if (this.sinceBatch < World.Rules.FounderBatchInterval) return;

        if (PickThicket() is not { } thicket) return;

        for (var i = 0; i < World.Rules.FounderBatch; i++) AddSabpole(NewFounder(thicket));
        FoundersSpawned += World.Rules.FounderBatch;
        this.sinceBatch = 0;
    }

    /// <summary>
    /// Nourishes the ground round <paramref name="centre"/>: most in the middle, falling off as a
    /// bell curve. How much and how far is different each time.
    /// </summary>
    private void DropNourishment(Vector2 centre)
    {
        var spread = World.Randomness.NextBetween(World.Rules.NourishmentDropMinSpread, World.Rules.NourishmentDropMaxSpread);
        var peak = World.Randomness.NextBetween(World.Rules.NourishmentDropMinPeak, World.Rules.NourishmentDropMaxPeak);

        foreach (var square in Grid.Near(centre, 3 * spread))
        {
            var middle = square.Corner + new Vector2(Grid.SquareSize / 2);
            var distance = Offset(centre, middle).Length();

            square.Nourishment += peak * float.Exp(-(distance * distance) / (2 * spread * spread));
        }
    }

    /// <summary>
    /// Where to spawn founders: the middle of a square with enough fresh plant area round it to count
    /// as a thicket, out of those with no sabpole within <see cref="WorldRules.FounderClearance"/>.
    /// Either the one with the most or any of them, as
    /// <see cref="WorldRules.FoundersPickBestThicket"/> says, or null if there are none.
    /// </summary>
    private Vector2? PickThicket()
    {
        var best = 0f;
        List<Vector2> thickets = [];

        foreach (var square in Grid.Squares)
        {
            if (square.Plants.Count == 0) continue;

            var middle = square.Corner + new Vector2(Grid.SquareSize / 2);
            var reach = World.Rules.ThicketReach * World.Rules.ThicketReach;
            var area = Grid.PlantsNear(middle, World.Rules.ThicketReach)
                .Where(plant => Offset(middle, plant.Position).LengthSquared() <= reach)
                .Sum(plant => plant.FreshArea);

            if (area < World.Rules.ThicketArea) continue;
            if (World.Rules.FoundersPickBestThicket && area <= best) continue;

            // Only now, since it's the dearer check and most squares fail the others.
            if (!IsClearOfSabpoles(middle)) continue;

            if (World.Rules.FoundersPickBestThicket) thickets.Clear();
            best = area;
            thickets.Add(middle);
        }

        return thickets.Count > 0 ? World.Randomness.Pick(thickets) : null;
    }

    /// <summary>
    /// Whether there's no sabpole within <see cref="WorldRules.FounderClearance"/>, so that founders
    /// wouldn't compete for food that others are already eating.
    /// </summary>
    private bool IsClearOfSabpoles(Vector2 position)
    {
        var clearance = World.Rules.FounderClearance * World.Rules.FounderClearance;
        return !Grid.SabpolesNear(position, World.Rules.FounderClearance).Any(sabpole => Offset(position, sabpole.Position).LengthSquared() < clearance);
    }

    /// <summary>
    /// One of the founders, as a baby in a thicket near <paramref name="thicket"/>. Much like the
    /// others, except where the founders' genome has a range to pick from, so that they're mostly
    /// fertile with each other.
    /// </summary>
    private Sabpole NewFounder(Vector2 thicket)
    {
        var genome = GenomeFiles.Founder(World, World.Founder);

        // The same size as one of its own children would be born.
        var radius = genome.BirthRadius;
        var energy = World.Rules.NewbornEnergyFraction * World.Rules.EnergyPerArea * genome.EnergyStorage * Growth.Area(radius);
        var scatter = new Vector2(World.Randomness.NextGaussian(), World.Randomness.NextGaussian()) * (World.Rules.ThicketReach / 3);

        return Swimming(new(World, genome, radius, energy) { Position = Wrap(thicket + scatter) }, World.Randomness.NextSingle() * float.Tau);
    }

    // Compatibility counts.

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

                // Whichever would do better as the mother.
                var distance = Genome.Distance(World, first.Genome, firstSeed, second.Genome, secondSeed);
                if (float.Min(Mating.Infertility(first.Genome, distance), Mating.Infertility(second.Genome, distance)) < 0.5f) continue;

                counts[i]++;
                counts[j]++;
            }
        }

        for (var i = 0; i < sabpoles.Count; i++) sabpoles[i].Sabpole.IncompatibleCount = counts[i];
    }
}
