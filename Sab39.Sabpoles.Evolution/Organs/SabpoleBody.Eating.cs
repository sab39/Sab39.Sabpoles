using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

// Eating.
public sealed partial class SabpoleBody
{
    public float WillingnessToEat => GetWillingness(EatEffector.UniqueId);

    // Every willingness is a signal from -1 to 1 read as 0 to 1, so an effector at rest is an
    // average 0.5.
    private float GetWillingness(OrganId effector) => (sabpole.Brain[effector] + 1) / 2;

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

        List<(Plant Plant, float Distance)> plants = [];
        foreach (var (plant, offset) in grid.PlantsNear(sabpole.Position, sabpole.Radius + grid.LargestPlantRadius))
        {
            // Trunks can't be eaten.
            if (plant.IsBare) continue;

            var reach = sabpole.Radius + plant.Radius;
            if (offset.LengthSquared() < reach * reach) plants.Add((plant, offset.Length()));
        }

        List<(Corpse Corpse, float Distance)> corpses = [];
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

    private float GetFoodOverlap(List<(Plant Plant, float Distance)> plants, List<(Corpse Corpse, float Distance)> corpses)
    {
        var plantOverlap = 0f;
        foreach (var (plant, distance) in plants) plantOverlap += GetOverlap(plant.Radius, distance) * plant.Freshness;

        if (Stomach is not { } stomach) return float.Min(1, plantOverlap / sabpole.Area);

        var meatOverlap = 0f;
        foreach (var (corpse, distance) in corpses) meatOverlap += GetOverlap(corpse.Radius, distance);

        var (forPlants, forMeat) = (PlantEatingEfficiency.Value, stomach.MeatEatingEfficiency.Value * stomach.GetDigestionEfficiency(sabpole));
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

            var eaten = corpse.Shrink(corpse.Richness > 0 ? float.Min(time * efficiency, room / corpse.Richness) : time * efficiency);
            time -= eaten / efficiency;
            stomach.Fill(eaten * corpse.Richness);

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
    /// to eat. Any plant gives more or less energy by how plentiful that is: see <see cref="World.EnergyMultiplier"/>.
    /// </remarks>
    /// <returns>How much of the time it has left.</returns>
    private float EatPlants(List<(Plant Plant, float Distance)> plants, float time)
    {
        if (plants.Count == 0) return time;

        var world = sabpole.World;
        var plantEnergy = world.Rules.PlantEnergyPerArea * world.EnergyMultiplier;
        var appetite = PlantEatingEfficiency.Value * time;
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

        return float.Max(0, time - (total / PlantEatingEfficiency.Value));
    }
    /// <summary>
    /// The area this sabpole's circle and another have in common, with their middles this far apart.
    /// </summary>
    private float GetOverlap(float radius, float distance)
    {
        var (r, p) = (sabpole.Radius, radius);

        if (distance >= r + p) return 0;
        if (distance <= float.Abs(r - p)) return Circle.Area(float.Min(r, p));

        // The two circular segments either side of the chord the circles cross at. The cosines are
        // clamped because rounding can take them just past ±1 when the circles barely touch or one
        // is barely inside the other, and the arccosine of that is NaN, which would poison the
        // whole brain through the food input.
        var rAngle = float.Acos(float.Clamp(((distance * distance) + (r * r) - (p * p)) / (2 * distance * r), -1, 1));
        var pAngle = float.Acos(float.Clamp(((distance * distance) + (p * p) - (r * r)) / (2 * distance * p), -1, 1));

        return (r * r * (rAngle - (float.Sin(2 * rAngle) / 2))) + (p * p * (pAngle - (float.Sin(2 * pAngle) / 2)));
    }
}
