using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

// Eating.
public sealed partial class SabpoleBody
{
    /// <summary>
    /// How much plant it can really eat a second: its <see cref="PlantEatingEfficiency"/>, less the bigger its stomach is, if it has one that works. Only for one that's been born.
    /// </summary>
    public float PlantEatingSpeed
    {
        get
        {
            if (Stomach is not { } stomach) return PlantEatingEfficiency.Value;

            var rules = sabpole.World.Get<MeatSettings>();
            return PlantEatingEfficiency.Value * float.Exp2(-float.Pow(stomach.Size.Value / rules.PlantEatingHalvingStomach, rules.StomachPlantEatingExponent));
        }
    }

    public float WillingnessToEat => sabpole.IsAsleep ? 0 : GetWillingness(sabpole.Brain[EatEffector.UniqueId]);

    // Every willingness is a signal from -1 to 1 read as 0 to 1, so an effector at rest is an
    // average 0.5.
    internal static float GetWillingness(float output) => (output + 1) / 2;

    /// <summary>
    /// How much there is to eat that it's overlapping, as a fraction of its own area, up to 1, as of the last
    /// time it was fed. Whichever of plants and meat it's worse at eating counts for less.
    /// </summary>
    [State]
    public float FoodOverlap { get; private set; }

    /// <summary>
    /// Whether there's anything it could eat where it is, even if it's too full or isn't willing to.
    /// </summary>
    private bool canEat => FoodOverlap > 0;

    /// <summary>
    /// How fast it's eating, from 0 to 1 for as fast as it could if it were in perfect health.
    /// </summary>
    [State]
    public float EatingSpeed { get; private set; }

    /// <summary>
    /// Whether it's in the middle of a meal of meat: it ate some the last time it lived, and its stomach still has room for a good bit more.
    /// </summary>
    /// <remarks>
    /// Digesting always makes a tiny bit of room, so one that's only topping up a full stomach doesn't count.
    /// </remarks>
    internal bool IsFillingStomach => this.ateMeat && Stomach is { } stomach && stomach.GetFullness(sabpole) < NearlyFullStomach;

    private const float NearlyFullStomach = 0.95f;

    private bool ateMeat;

    /// <summary>
    /// Eats from whatever it's touching, and leaves some nourishment in the ground, a little of it only for being there.
    /// </summary>
    /// <remarks>
    /// It eats whenever it touches food, wants to and has room. It only has one mouth, so it eats any meat first, and plants with whatever time that leaves. How much time it has is how long it's been, less for being
    /// less willing or less healthy.
    /// </remarks>
    private void Eat(float seconds)
    {
        var world = sabpole.World;
        var grid = world.Grid;
        grid.EnrichByLiving(sabpole.Position, world.Rules.PresenceNourishmentPerArea * sabpole.Area * seconds);
        this.ateMeat = false;

        if (sabpole.IsAsleep)
        {
            EatingSpeed = 0;
            return;
        }

        var plants = this.touchedPlants;
        plants.Clear();
        foreach (var (plant, offset) in grid.PlantsNear(sabpole.Position, sabpole.Radius + grid.LargestPlantRadius))
        {
            // Trunks can't be eaten.
            if (plant.IsBare) continue;

            var reach = sabpole.Radius + plant.Radius;
            if (offset.LengthSquared() < reach * reach) plants.Add((plant, offset.Length()));
        }

        var corpses = this.touchedCorpses;
        corpses.Clear();
        if (Stomach is not null && grid.CorpseCount > 0)
        {
            foreach (var (corpse, offset) in grid.CorpsesNear(sabpole.Position, sabpole.Radius + grid.LargestCorpseRadius))
            {
                var reach = sabpole.Radius + corpse.Radius;
                if (offset.LengthSquared() < reach * reach) corpses.Add((corpse, offset.Length()));
            }
        }

        var couldEat = canEat;
        FoodOverlap = GetFoodOverlap(plants, corpses);
        if (canEat && !couldEat) reachingFood = 1;

        var time = WillingnessToEat * sabpole.Effectiveness * seconds;
        var left = EatPlants(plants, EatMeat(corpses, time));
        EatingSpeed = float.Clamp((time - left) / seconds, 0, 1);
    }

    // What it's touching while it eats, kept so as not to make new lists each time.
    private readonly List<(Plant Plant, float Distance)> touchedPlants = [];
    private readonly List<(Corpse Corpse, float Distance)> touchedCorpses = [];

    private float GetFoodOverlap(List<(Plant Plant, float Distance)> plants, List<(Corpse Corpse, float Distance)> corpses)
    {
        var plantOverlap = 0f;
        foreach (var (plant, distance) in plants) plantOverlap += Circle.Overlap(sabpole.Radius, plant.Radius, distance) * plant.Freshness;

        if (Stomach is not { } stomach) return float.Min(1, plantOverlap / sabpole.Area);

        var meatOverlap = 0f;
        foreach (var (corpse, distance) in corpses) meatOverlap += Circle.Overlap(sabpole.Radius, corpse.Radius, distance);

        var (forPlants, forMeat) = (PlantEatingSpeed, stomach.MeatEatingEfficiency.Value * stomach.GetDigestionEfficiency(sabpole));
        return float.Min(1, ((plantOverlap * forPlants) + (meatOverlap * forMeat)) / (float.Max(forPlants, forMeat) * sabpole.Area));
    }

    /// <summary>
    /// Eats meat, as fast as its efficiency at that says, until its stomach's full. Some of the nourishment in it ends up in the ground.
    /// </summary>
    /// <returns>How much of the time it has left.</returns>
    private float EatMeat(List<(Corpse Corpse, float Distance)> corpses, float time)
    {
        if (Stomach is not { } stomach || corpses.Count == 0) return time;

        var (world, efficiency) = (sabpole.World, stomach.MeatEatingEfficiency.Value);
        foreach (var (corpse, _) in corpses)
        {
            var room = stomach.GetCapacity(sabpole) - stomach.Contents;
            if (time <= 0 || room <= 0) break;

            // How plentiful energy is changes how filling meat is, not what comes of it once it's in there. How rich it is is the other way round. Balancing makes no difference to either.
            var filling = world.Get<MeatSettings>().MeatFilling * world.Rules.EnergyMultiplier;
            var eaten = corpse.Shrink(filling > 0 ? float.Min(time * efficiency, room / filling) : time * efficiency);
            time -= eaten / efficiency;
            stomach.Fill(eaten * filling, corpse.Richness);
            this.ateMeat |= eaten > 0;

            world.Grid.EnrichByDying(sabpole.Position, world.Rules.DeathNourishmentPerArea * world.Get<MeatSettings>().EatenMeatNourishment * eaten);
            world.Grid.NoteEaten(corpse);
        }

        return float.Max(0, time);
    }

    /// <summary>
    /// Eats plants, as fast as its efficiency at that says, from each in turn. It never takes more than it has room for.
    /// </summary>
    /// <remarks>
    /// A dying plant is worth less, in proportion to how fresh it still is, though it takes as long
    /// to eat. Any plant gives more or less energy by how plentiful that is: see <see cref="World.PlantEnergyMultiplier"/>.
    /// </remarks>
    /// <returns>How much of the time it has left.</returns>
    private float EatPlants(List<(Plant Plant, float Distance)> plants, float time)
    {
        if (plants.Count == 0) return time;

        var world = sabpole.World;
        var plantEnergy = world.Rules.PlantEnergyPerArea * world.PlantEnergyMultiplier;
        var appetite = PlantEatingSpeed * time;
        var total = 0f;

        foreach (var (plant, _) in plants)
        {
            if (appetite <= 0 || sabpole.Energy >= sabpole.Capacity) break;

            var room = (sabpole.Capacity - sabpole.Energy) / (plantEnergy * plant.Freshness);
            var eaten = plant.Shrink(float.Min(appetite, room));
            appetite -= eaten;
            total += eaten;

            sabpole.Gain(eaten * plantEnergy * plant.Freshness);
        }

        if (total <= 0) return time;

        world.Grid.Enrich(sabpole.Position, world.Get<EatingSettings>().EatenNourishmentPerArea * total);
        foreach (var (plant, _) in plants)
        {
            world.Grid.NoteEaten(plant);
            if (plant.IsGone) world.Grid.ClearAway(plant);
        }

        return float.Max(0, time - (total / PlantEatingSpeed));
    }
}
