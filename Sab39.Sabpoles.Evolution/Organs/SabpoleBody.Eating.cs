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
    /// How much plant it is overlapping, as a fraction of its own area, up to 1, as of the last
    /// time it was fed.
    /// </summary>
    [State]
    public float FoodOverlap { get; private set; }

    /// <summary>
    /// Whether there's anything it could eat where it is, even if it's too full or isn't willing to.
    /// </summary>
    private bool canEat => FoodOverlap > 0;

    /// <summary>
    /// How fast it's eating, from 0 to 1 for as fast as it could if it were young.
    /// </summary>
    [State]
    public float EatingSpeed { get; private set; }

    /// <summary>
    /// Eats from the plants it's touching, and leaves some nourishment in the ground, a little of it only for being there.
    /// </summary>
    private void Eat(float seconds)
    {
        var world = sabpole.World;
        var grid = world.Grid;

        List<(Plant Plant, float Distance)> touched = [];
        foreach (var (plant, offset) in grid.PlantsNear(sabpole.Position, sabpole.Radius + grid.LargestPlantRadius))
        {
            // Trunks can't be eaten.
            if (plant.IsBare) continue;

            var reach = sabpole.Radius + plant.Radius;
            if (offset.LengthSquared() < reach * reach) touched.Add((plant, offset.Length()));
        }

        var eaten = Eat(touched, seconds);
        grid.Enrich(sabpole.Position, world.Get<EatingSettings>().EatenNourishmentPerArea * eaten);
        grid.EnrichByLiving(sabpole.Position, world.Rules.PresenceNourishmentPerArea * sabpole.Area * seconds);
        if (eaten <= 0) return;

        foreach (var (plant, _) in touched)
        {
            grid.NoteEaten(plant);
            if (plant.IsGone) grid.ClearAway(plant);
        }
    }

    /// <remarks>
    /// It eats whenever it touches food, wants to and isn't full. Its eating efficiency, weakened by poor health,
    /// is how much plant area it can take per second at full willingness, and proportionally less at
    /// less, taken from the plants in turn. It never takes more than it has room for.
    ///
    /// A dying plant is worth less, in proportion to how fresh it still is, though it takes as long
    /// to eat. Any plant gives more or less energy by how plentiful that is: see <see cref="World.EnergyMultiplier"/>.
    /// </remarks>
    /// <returns>How much plant area it ate.</returns>
    private float Eat(List<(Plant Plant, float Distance)> touched, float seconds)
    {
        var couldEat = canEat;

        var overlap = 0f;
        foreach (var (plant, distance) in touched) overlap += GetOverlap(plant, distance) * plant.Freshness;

        FoodOverlap = float.Min(1, overlap / sabpole.Area);
        if (canEat && !couldEat) reachingFood = 1;

        EatingSpeed = 0;
        if (touched.Count == 0) return 0;

        var plantEnergy = sabpole.World.Rules.PlantEnergyPerArea * sabpole.World.EnergyMultiplier;
        var appetite = EatingEfficiency.Value * WillingnessToEat * sabpole.Effectiveness * seconds;
        var total = 0f;

        foreach (var (plant, _) in touched)
        {
            var room = (sabpole.Capacity - sabpole.Energy) / (plantEnergy * plant.Freshness);
            var eaten = plant.Shrink(float.Min(appetite, room));
            appetite -= eaten;
            total += eaten;

            sabpole.Gain(eaten * plantEnergy * plant.Freshness);

            if (appetite <= 0 || sabpole.Energy >= sabpole.Capacity) break;
        }

        EatingSpeed = float.Min(1, total / (EatingEfficiency.Value * seconds));

        return total;
    }

    /// <summary>
    /// The area this sabpole's circle and a plant's have in common, with their middles this far apart.
    /// </summary>
    private float GetOverlap(Plant plant, float distance)
    {
        var (r, p) = (sabpole.Radius, plant.Radius);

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
