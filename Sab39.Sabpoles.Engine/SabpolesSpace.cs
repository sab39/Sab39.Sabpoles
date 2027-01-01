using System.Numerics;

using Sab39.Sabric.Engine;
using Sab39.Sabpoles.Engine.Saving;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What runs a world: has everything in it live, bump into each other and die, grows its plants, and founds it.
/// </summary>
/// <remarks>
/// What sabpoles do is up to them, in the Evolution project, and what there is in the world besides them is all in its <see cref="World"/>.
/// </remarks>
public sealed class SabpolesSpace(SabpolesSession session) : GameSpaceBase<SabpolesObjectBase>(session)
{
    /// <summary>
    /// What everything here has in common: its rules and random numbers, and what there is in it besides sabpoles.
    /// </summary>
    public World World { get; } = session.World;

    /// <inheritdoc cref="World.Grid"/>
    public WorldGrid Grid => World.Grid;

    private Currents currents => World.Currents;

    /// <summary>
    /// The living sabpoles, in the order they came into the world.
    /// </summary>
    public IEnumerable<Sabpole> Sabpoles => GameObjects.OfType<SabpoleObject>().Select(each => each.Sabpole);

    // Saving.

    /// <summary>
    /// The world as it is now. The sabpoles are themselves rather than copies, so it has to be
    /// written before the next tick.
    /// </summary>
    internal SavedWorld ToSaved()
    {
        var sabpoles = Sabpoles.ToList();
        var ids = sabpoles.ToDictionary(sabpole => sabpole.Serial, sabpole => sabpole.Id);

        // A pair can still be down as touching if one has just died, but then they never touch again.
        var pairs = this.touching.Where(pair => ids.ContainsKey(pair.Item1) && ids.ContainsKey(pair.Item2)).Order();

        WorldFile world = new(
            Files.Format,
            World.Seed,
            new(SeededRandom.Algorithm, World.Randomness.State),
            Session.Ticks,
            Session.TotalMillis,
            Files.FromVector(Torus.Size),
            World.RuleValues,
            this.nextSerial,
            new(IsFounding, this.sinceBatch, this.untilDrop),
            new(this.plantStepDue, this.spawnAttemptsDue),
            [.. Grid.Squares.Select(square => square.Nourishment)],
            [.. Grid.Squares.SelectMany(square => square.Plants).Select(PlantFile.From)],
            [.. sabpoles.Select(sabpole => sabpole.Id)],
            [.. pairs.Select(pair => new[] { ids[pair.Item1], ids[pair.Item2] })],
            BalancingFile.From(World.Balancing, uncounted),
            CurrentsFile.From(currents),
            [.. Grid.Squares.Select(square => square.LatelyFromLiving)],
            [.. Grid.Squares.Select(square => square.LatelyFromDying)],
            [.. Grid.Squares.SelectMany(square => square.Corpses).Select(CorpseFile.From)]);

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
        foreach (var (i, lately) in (world.LatelyFromLiving ?? []).Index()) Grid.Squares[i].LatelyFromLiving = lately;
        foreach (var (i, lately) in (world.LatelyFromDying ?? []).Index()) Grid.Squares[i].LatelyFromDying = lately;
        foreach (var plant in world.Plants ?? []) Grid.AddPlant(plant.ToPlant(World));
        foreach (var corpse in world.Corpses ?? []) Grid.AddCorpse(corpse.ToCorpse(World));

        foreach (var sabpole in saved.Sabpoles)
        {
            sabpole.Serial = this.nextSerial++;
            AddLiving(new(sabpole));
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
            (IsFounding, this.sinceBatch, this.untilDrop) = (founding.IsFounding, founding.SinceBatch, founding.UntilDrop);
        }

        if (world.Balancing is { } balancing)
        {
            World.Balancing.Restore(balancing.Growth, balancing.Plenty, balancing.Standing, balancing.HasBoomed);

            // Births and deaths are counted from zero again, so this makes it as many since the last time as there were.
            this.birthsBalanced = -balancing.Uncounted;
        }

        if (world.Currents is { } flowing) currents.Restore((flowing.Second, flowing.SteadyCover, flowing.VaryingCover), flowing.Eddies.Select(eddy => eddy.ToEddy()), world.Millis);
        if (world.Due is { } due) (this.plantStepDue, this.spawnAttemptsDue) = (due.PlantStep, due.Seedlings);
    }

    /// <remarks>
    /// In order: think and swim, bump into each other, live and eat if it's time to, give birth and die; then, five times
    /// a second, grow, wither and sprout plants, decay corpses, fade and spread nourishment, found, and balance the population.
    /// </remarks>
    protected override void OnAdvance(long delta)
    {
        var seconds = delta / 1000f;

        currents.Update(Session.TotalMillis);
        World.Splashes.Advance(seconds);

        // Births and deaths make new lists rather than changing these.
        var (objects, sabpoles) = this.living ??= ListLiving();

        var largest = 0f;
        foreach (var sabpole in sabpoles)
        {
            sabpole.Think(seconds);
            sabpole.Move(seconds);
            Grid.Refile(sabpole);
            largest = float.Max(largest, sabpole.Radius);
        }

        Grid.LargestThingRadius = largest;
        Collide();

        foreach (var each in objects) Live(each, seconds);

        // Only now, since any of them could have killed another.
        foreach (var each in objects)
        {
            if (each.Sabpole.IsDead) Die(each);
        }

        StepPlants(seconds);
        if (countsCompatibility) CountCompatibility(seconds);

        foreach (var each in objects) each.CatchUp();
        Grid.AnnounceChanges();
    }

    // Bumping into each other.

    /// <summary>
    /// The pairs touching as of the last tick, by serial, to tell when two start touching.
    /// </summary>
    private HashSet<(long, long)> touching = [];
    private HashSet<(long, long)> stillTouching = [];

    /// <summary>
    /// Those pushed out of the way of others, who might be in another square now.
    /// </summary>
    private readonly List<Sabpole> pushed = [];

    /// <summary>
    /// The pairs that have only just started touching, in the order they were found.
    /// </summary>
    private readonly List<(Sabpole, Sabpole)> met = [];

    /// <summary>
    /// Pushes every overlapping pair of sabpoles apart and bounces them off each other. A pair that has
    /// only just started touching gets its chance to mate.
    /// </summary>
    /// <remarks>
    /// By going through the squares, and comparing those in each only with each other and with those in the squares after it, so that each pair only comes up once.
    /// </remarks>
    private void Collide()
    {
        var largest = Grid.LargestThingRadius;

        foreach (var square in Grid.OccupiedSquares)
        {
            var here = square.ThingList;
            for (var i = 0; i < here.Count; i++)
            {
                for (var j = i + 1; j < here.Count; j++) Bump((Sabpole)here[i], (Sabpole)here[j]);
            }

            foreach (var (other, offset) in Grid.SquaresAfter(square, 2 * largest))
            {
                var there = other.ThingList;
                if (there.Count == 0) continue;

                foreach (Sabpole first in here)
                {
                    // Most aren't near enough to that side of their square to touch anything in the other one.
                    if (!IsInReach(first.Position - square.Corner, offset, first.Radius + largest)) continue;

                    foreach (Sabpole second in there) Bump(first, second);
                }
            }
        }

        // Not until now, since going through a square can't have anything come or go.
        foreach (var sabpole in this.pushed) Grid.Refile(sabpole);
        this.pushed.Clear();

        (this.touching, this.stillTouching) = (this.stillTouching, this.touching);
        this.stillTouching.Clear();

        foreach (var (first, second) in this.met) Meet(first, second);
        this.met.Clear();
    }

    /// <summary>
    /// Whether any of a square is within a distance of somewhere.
    /// </summary>
    /// <param name="position">Where, from the top left corner of the square that's in.</param>
    /// <param name="offset">The way from that corner to the other square's.</param>
    /// <param name="distance">The distance.</param>
    private bool IsInReach(Vector2 position, Vector2 offset, float distance)
    {
        var toCorner = offset - position;
        var nearest = Vector2.Clamp(Vector2.Zero, toCorner, toCorner + new Vector2(Grid.SquareSize));

        return nearest.LengthSquared() < distance * distance;
    }

    /// <summary>
    /// Pushes two sabpoles apart if they overlap, and bounces them off each other, perfectly
    /// elastically and without friction, so a glancing blow doesn't spin either.
    /// </summary>
    private void Bump(Sabpole one, Sabpole other)
    {
        var reach = one.Radius + other.Radius;
        if (Torus.Offset(one.Position, other.Position).LengthSquared() >= reach * reach) return;

        // Whichever came into the world first, whichever square each is in.
        var (first, second) = one.Serial < other.Serial ? (one, other) : (other, one);
        var offset = Torus.Offset(first.Position, second.Position);
        var distance = offset.Length();
        var normal = distance > 0 ? offset / distance : Vector2.UnitX;
        var (firstShare, secondShare) = Shares(first, second);

        var overlap = reach - distance;
        first.Position = Torus.Wrap(first.Position - (normal * overlap * firstShare));
        second.Position = Torus.Wrap(second.Position + (normal * overlap * secondShare));

        this.pushed.Add(first);
        this.pushed.Add(second);

        var closing = Vector2.Dot(second.Velocity - first.Velocity, normal);
        if (closing < 0)
        {
            // Elastic: each takes back twice its share of the closing speed.
            first.Velocity += normal * (2 * closing * firstShare);
            second.Velocity -= normal * (2 * closing * secondShare);
        }

        var pair = (first.Serial, second.Serial);
        this.stillTouching.Add(pair);
        if (!this.touching.Contains(pair)) this.met.Add((first, second));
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
        first.Touch(second);
        second.Touch(first);

        var (outcome, firstState, secondState) = Mating.Attempt(first, second);

        var rules = World.Get<ReproductionSettings>();
        var push = outcome switch
        {
            Mating.Outcome.NeitherTried => 0,
            Mating.Outcome.Conceived => rules.MatingPush,
            _ => rules.FailedMatingPush,
        };
        if (push > 0) PushApart(first, second, push);

        Collided?.Invoke(this, new(first, firstState, second, secondState, outcome));
    }

    /// <summary>
    /// Sends two sabpoles away from each other this much faster, the lighter the more.
    /// </summary>
    private static void PushApart(Sabpole first, Sabpole second, float speed)
    {
        var offset = Torus.Offset(first.Position, second.Position);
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

    private void Live(SabpoleObject living, float seconds)
    {
        var sabpole = living.Sabpole;
        if (sabpole.IsDead) return;

        if (sabpole.Live(seconds) && sabpole.Body.IsDueToGiveBirth)
        {
            var (child, lost) = sabpole.Body.GiveBirth();
            AddSabpole(Born(sabpole, child));
            Births++;

            // As much as a plant holding that much energy would leave by dying.
            Grid.Enrich(sabpole.Position, World.Rules.DyingNourishmentPerArea * lost / World.Rules.PlantEnergyPerArea);
        }
    }

    private void Die(SabpoleObject living)
    {
        var sabpole = living.Sabpole;

        Grid.AddCorpse(sabpole.LeaveCorpse());
        RemoveLiving(living);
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

    /// <summary>
    /// The living sabpoles as objects and as themselves, for going through every tick. Null when somebody's been born or died since they were last wanted.
    /// </summary>
    private (List<SabpoleObject> Objects, List<Sabpole> Sabpoles)? living;

    private (List<SabpoleObject> Objects, List<Sabpole> Sabpoles) ListLiving()
    {
        var objects = GameObjects.OfType<SabpoleObject>().ToList();
        return (objects, [.. objects.Select(each => each.Sabpole)]);
    }

    private void AddLiving(SabpoleObject living)
    {
        Add(living);
        Grid.AddThing(living.Sabpole);
        Population++;
        this.living = null;
    }

    private void RemoveLiving(SabpoleObject living)
    {
        Remove(living);
        Grid.RemoveThing(living.Sabpole);
        Population--;
        this.living = null;
    }

    private void AddSabpole(Sabpole sabpole)    {
        sabpole.Serial = this.nextSerial++;
        sabpole.Id = SabpoleIds.Create(World.Seed, sabpole.Serial);
        AddLiving(new(sabpole));
    }

    /// <summary>
    /// Places a newborn just behind its mother, swimming off within a quarter turn of the way she
    /// faces, which is likelier to be along food than away from it.
    /// </summary>
    private Sabpole Born(Sabpole mother, Sabpole child)
    {
        child.Position = Torus.Wrap(mother.Position - (Sabpole.GetHeading(mother.Rotation) * (mother.Radius + child.Radius)));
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
        sabpole.Velocity = Sabpole.GetHeading(heading) * World.Get<MovementSettings>().StartingSwimSpeed;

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
    private const float PlantStepsPerSecond = 5;

    private void StepPlants(float seconds)
    {
        const float stepLength = 1 / PlantStepsPerSecond;

        this.plantStepDue += seconds;
        if (this.plantStepDue < stepLength) return;

        var step = this.plantStepDue;
        this.plantStepDue = 0;

        FindRoom(step);

        List<Plant> gone = [];
        List<Plant> starved = [];
        foreach (var square in Grid.Squares)
        {
            foreach (var plant in square.Plants)
            {
                if (plant.IsBare)
                {
                    plant.Wait(step, square.Nourishment);
                    if (!TryRegrow(plant) && plant.HasTrunkStarved) starved.Add(plant);
                }
                else
                {
                    if (plant.IsGrowing) Grow(plant, step); else Wither(plant, step);
                    if (plant.IsGone) gone.Add(plant);
                }
            }
        }

        foreach (var plant in gone) Grid.ClearAway(plant);
        foreach (var plant in starved)
        {
            Grid.Enrich(plant.Position, World.Rules.DyingTrunkNourishmentPerArea * Circle.Area(plant.TrunkRadius));
            Grid.RemovePlant(plant);
        }

        Grid.UpdateLargestPlantRadius();
        Grid.StepCorpses(currents, step);
        Grid.CarryNourishment(currents, step);
        Grid.StepNourishment(step);
        SpawnSeedlings(step);
        Nourish(step);
        Found(step);
        Balance(step);
    }

    // How many had been born and died when the population was last balanced.
    private int birthsBalanced;
    private int deathsBalanced;

    /// <summary>
    /// How many more have been born than died since then.
    /// </summary>
    private int uncounted => Births - this.birthsBalanced - (Deaths - this.deathsBalanced);

    private void Balance(float seconds)
    {
        World.Balancing.Update(World.Rules, Population, uncounted, IsFounding, seconds);
        (this.birthsBalanced, this.deathsBalanced) = (Births, Deaths);
    }

    /// <summary>
    /// Works out how much room every growing plant has, as far as it could grow this step, and all bare trunks, as far as they could grow back.
    /// </summary>
    /// <remarks>
    /// Finding each pair once, in the same way as <see cref="Collide"/>, before any of them grow. So two growing towards each other can overlap by as much as they
    /// grow in one step, before both stop.
    /// </remarks>
    private void FindRoom(float seconds)
    {
        var (largest, most) = (0f, 0f);
        foreach (var square in Grid.Squares)
        {
            foreach (var plant in square.PlantList)
            {
                plant.Room = plant.IsGrowing ? plant.RadiusAfterGrowing(seconds) + 1 : plant.IsBare ? World.Rules.SeedlingRadius : 0;
                (largest, most) = (float.Max(largest, plant.Extent), float.Max(most, plant.Room));
            }
        }

        foreach (var square in Grid.Squares)
        {
            var here = square.PlantList;
            if (here.Count == 0) continue;

            for (var i = 0; i < here.Count; i++)
            {
                for (var j = i + 1; j < here.Count; j++) ShareRoom(here[i], here[j], here[j].PositionInSquare - here[i].PositionInSquare);
            }

            foreach (var (other, offset) in Grid.SquaresAfter(square, largest + most))
            {
                var there = other.PlantList;
                if (there.Count == 0) continue;

                foreach (var first in here)
                {
                    if (!IsInReach(first.PositionInSquare, offset, float.Max(first.Room + largest, first.Extent + most))) continue;

                    foreach (var second in there) ShareRoom(first, second, offset + second.PositionInSquare - first.PositionInSquare);
                }
            }
        }
    }

    /// <summary>
    /// Leaves each of two plants only as much room as there is before it would touch the other or its trunk.
    /// </summary>
    private static void ShareRoom(Plant first, Plant second, Vector2 offset)
    {
        if (first.IsDying && second.IsDying) return;

        var distance = offset.Length();
        first.Room = float.Min(first.Room, distance - second.Extent);
        second.Room = float.Min(second.Room, distance - first.Extent);
    }

    /// <summary>
    /// Grows a plant as far as it has room to, and pays the ground under it for the growth: dearer
    /// the bigger it already is. Ground that can't pay stops it growing, except that growing back onto its trunk costs less and doesn't stop for that.
    /// </summary>
    private void Grow(Plant plant, float seconds)
    {
        var gained = plant.Grow(seconds, plant.Room);
        if (gained <= 0) return;

        Grid.NotePlantGrowth(plant);
        Grid.NoteChanged(plant);
        var isGrowingBack = plant.HasTrunk && !plant.IsGrowingTrunk;
        var cost = World.Rules.GrowthNourishmentPerArea * (1 + (plant.Area / World.Rules.GrowthCostDoublingArea)) * gained;
        if (isGrowingBack) cost *= World.Rules.RegrowthCost;

        if (Grid.Deplete(plant.Position, cost) < cost && !isGrowingBack) plant.StopGrowing();
    }

    /// <summary>
    /// Has a plant grow back from its bare trunk, if it's waited long enough and the ground is nourished enough.
    /// </summary>
    private bool TryRegrow(Plant plant)
    {
        var rules = World.Rules;
        if (!plant.IsReadyToRegrow || Grid.At(plant.Position).Nourishment < rules.RegrowthNourishment) return false;

        // Hardly ever, since nothing else grows over trunks. Any smaller and it would be gone again straight away.
        if (plant.Room < rules.SeedlingRadius / 2) return false;

        plant.Regrow(plant.Room);
        Grid.NotePlantGrowth(plant);
        Grid.NoteChanged(plant);

        return true;
    }

    /// <summary>
    /// Lets a dying plant die a little more, giving back nourishment to the ground under it as it
    /// goes: less if it has a trunk, which gives some back when it dies itself.
    /// </summary>
    private void Wither(Plant plant, float seconds)
    {
        var lost = plant.Wither(seconds);
        if (lost <= 0) return;

        var perArea = plant.HasTrunk ? World.Rules.TrunkedDyingNourishmentPerArea : World.Rules.DyingNourishmentPerArea;
        Grid.Enrich(plant.Position, perArea * plant.Area * lost);
        Grid.NoteChanged(plant);
    }

    /// <summary>
    /// How big a new plant at <paramref name="position"/> could be before it touched any other or its trunk, up to <paramref name="limit"/>: zero or less if it is already
    /// inside one.
    /// </summary>
    private float Room(Vector2 position, float limit)
    {
        var room = limit;

        foreach (var (other, offset) in Grid.PlantsNear(position, limit + Grid.LargestPlantRadius)) room = float.Min(room, offset.Length() - other.Extent);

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
        var crowding = 0;
        foreach (var (_, offset) in Grid.PlantsNear(position, World.Rules.CrowdingReach))
        {
            if (offset.LengthSquared() <= crowdingReach) crowding++;
        }

        var room = 1 - float.Min(1, crowding / World.Rules.FullyCrowdedNeighbours);

        return room * room;
    }

    // Founding.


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

    // Starting due, so the first can come at once.
    private float sinceBatch = session.World.Rules.FounderBatchInterval;

    /// <summary>
    /// While the world needs it, spawns a batch of founders into a thicket once there's one that can feed them.
    /// </summary>
    private void Found(float seconds)
    {
        var foundingRate = 1f;

        if (World.Rules.FoundingFades)
        {
            foundingRate = Faded(World.Rules.FullFoundingPopulation, World.Rules.NoFoundingPopulation);
            IsFounding = foundingRate > 0;
        }
        else
        {
            if (Population >= World.Rules.StartingPopulation) IsFounding = false;
            if (Population < World.Rules.RefoundingPopulation) IsFounding = true;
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
    /// How much of the world plants and corpses cover, as a fraction, a dying plant counting for less the less fresh it is, but never for less than its trunk.
    /// </summary>
    private float GetFoodCover()
    {
        var area = 0.0;
        foreach (var square in Grid.Squares)
        {
            if (square.Plants.Count == 0 && square.Corpses.Count == 0) continue;

            var here = 0.0;
            foreach (var plant in square.PlantList) here += float.Max(plant.FreshArea, Circle.Area(plant.TrunkRadius));
            foreach (var corpse in square.Corpses) here += corpse.Area;
            area += (float)here;
        }

        return (float)area / (Torus.Size.X * Torus.Size.Y);
    }

    /// <summary>
    /// How often nourishment drops with plants and corpses covering this much of the world, as a fraction of how often it does when there aren't any: see
    /// <see cref="WorldRules.DropHalvingCover"/>.
    /// </summary>
    internal static float GetDroppingRate(float cover, WorldRules rules)
        => float.Lerp(rules.LeastDropping, 1, float.Exp2(-cover / rules.DropHalvingCover));

    // Starting due, so the first drop lands at once.
    private float untilDrop;

    /// <summary>
    /// Drops nourishment somewhere now and then: the scarcer plants and corpses are, the more often, and the more of it.
    /// </summary>
    private void Nourish(float seconds)
    {
        var rate = GetDroppingRate(GetFoodCover(), World.Rules);

        this.untilDrop -= seconds * rate;
        if (this.untilDrop > 0) return;

        DropNourishment(new Vector2(World.Randomness.NextSingle(), World.Randomness.NextSingle()) * Torus.Size, rate);
        this.untilDrop = World.Randomness.NextBetween(World.Rules.NourishmentDropMinInterval, World.Rules.NourishmentDropMaxInterval);
    }

    /// <summary>
    /// Nourishes the ground round <paramref name="centre"/>: most in the middle, falling off as a
    /// bell curve. How much and how far is different each time.
    /// </summary>
    /// <param name="centre">Where the middle of it is.</param>
    /// <param name="size">How big it can get, from 0 for only as big as the smallest to 1 for as big as they come.</param>
    private void DropNourishment(Vector2 centre, float size)
    {
        float pick(float least, float most) => World.Randomness.NextBetween(least, float.Lerp(least, most, size));

        var spread = pick(World.Rules.NourishmentDropMinSpread, World.Rules.NourishmentDropMaxSpread);
        var peak = pick(World.Rules.NourishmentDropMinPeak, World.Rules.NourishmentDropMaxPeak);

        foreach (var square in Grid.Near(centre, 3 * spread))
        {
            var middle = square.Corner + new Vector2(Grid.SquareSize / 2);
            var distance = Torus.Offset(centre, middle).Length();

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
            var area = 0f;
            foreach (var (plant, offset) in Grid.PlantsNear(middle, World.Rules.ThicketReach))
            {
                if (offset.LengthSquared() <= reach) area += plant.FreshArea;
            }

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
        foreach (var thing in Grid.ThingsNear(position, World.Rules.FounderClearance))
        {
            if (Torus.Offset(position, thing.Position).LengthSquared() < clearance) return false;
        }

        return true;
    }

    /// <summary>
    /// One of the founders, as a baby in a thicket near <paramref name="thicket"/>. Much like the
    /// others, except for a few genes that are picked from a range, so that they're mostly
    /// fertile with each other.
    /// </summary>
    private Sabpole NewFounder(Vector2 thicket)
    {
        var founder = Founders.Create(World, World.Randomness.AsRandom);

        // The same size as one of its own children would be born.
        var radius = founder.Body.BirthRadius;
        var energy = World.Get<ReproductionSettings>().NewbornEnergyFraction * founder.Body.GetStorage(World) * Circle.Area(radius);
        var scatter = new Vector2(World.Randomness.NextGaussian(), World.Randomness.NextGaussian()) * (World.Rules.ThicketReach / 3);

        return Swimming(new(World, founder, radius, energy) { Position = Torus.Wrap(thicket + scatter) }, World.Randomness.NextSingle() * float.Tau);
    }

    // Compatibility counts.

    /// <summary>
    /// Whether every sabpole's incompatible count is kept up to date, for showing above it.
    /// </summary>
    /// <remarks>
    /// Off: comparing every pair is expensive, and the probe reports the same
    /// thing for the population as a whole. Left switchable for when it's wanted on screen again.
    /// </remarks>
    private static bool countsCompatibility => false;

    /// <summary>
    /// Time since every sabpole's incompatible count was last refreshed, in seconds.
    /// </summary>
    private float sinceCompatibilityCounted = float.PositiveInfinity;

    /// <summary>
    /// How often incompatible counts are refreshed. Rarely, because it compares every sabpole with
    /// every other.
    /// </summary>
    private const float CompatibilityCountInterval = 1;

    /// <summary>
    /// Counts, for every sabpole, how many others it isn't more likely than not to be fertile
    /// with.
    /// </summary>
    private void CountCompatibility(float seconds)
    {
        this.sinceCompatibilityCounted += seconds;
        if (this.sinceCompatibilityCounted < CompatibilityCountInterval) return;

        this.sinceCompatibilityCounted = 0;

        var sabpoles = GameObjects.OfType<SabpoleObject>().ToList();
        var counts = new int[sabpoles.Count];

        for (var i = 0; i < sabpoles.Count; i++)
        {
            for (var j = i + 1; j < sabpoles.Count; j++)
            {
                var (first, second) = (sabpoles[i].Sabpole, sabpoles[j].Sabpole);

                // Whichever would do better as the mother.
                var distance = first.GetGeneticDistance(second);
                if (float.Min(Mating.GetInfertility(World, first.Body, distance), Mating.GetInfertility(World, second.Body, distance)) < 0.5f) continue;

                counts[i]++;
                counts[j]++;
            }
        }

        for (var i = 0; i < sabpoles.Count; i++) sabpoles[i].IncompatibleCount = counts[i];
    }
}
