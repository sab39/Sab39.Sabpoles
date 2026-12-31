using System.Numerics;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class TrunksTests
{
    private const int TickMillis = 4;

    private static readonly Vector2 middle = new(455, 305);

    /// <summary>
    /// A run with no founders, currents or eddies, and next to no nourishment but what a test puts there.
    /// </summary>
    private sealed class Run
    {
        private long elapsed;

        public Run(params (string Name, float Value)[] rules)
        {
            Dictionary<string, float> all = new()
            {
                ["noFoundingPopulation"] = 0,
                ["fullFoundingPopulation"] = 0,
                ["currentSpeed"] = 0,
                ["currentVariation"] = 0,
                ["eddySpeed"] = 0,
                ["nourishmentDropMinPeak"] = 0,
                ["nourishmentDropMaxPeak"] = 0,
                ["seedlingsPerFertileArea"] = 0,
            };
            foreach (var (name, value) in rules) all[name] = value;

            Session = SabpolesSession.Create(1, "lively", all);
            Session.Init();
        }

        public SabpolesSession Session { get; }
        public World World => Session.World;
        public WorldGrid Grid => World.Grid;

        public void For(float seconds)
        {
            for (var i = 0; i < seconds * 1000 / TickMillis; i++) Session.Tick(this.elapsed += TickMillis);
        }

        public Plant Add(Vector2 position, float radius)
        {
            Plant plant = new(World, position, radius);
            Grid.AddPlant(plant);
            return plant;
        }

        /// <summary>
        /// Adds a plant that's big enough for a trunk, and has one.
        /// </summary>
        public Plant AddWithTrunk()
        {
            Grid.Enrich(middle, 20);
            var plant = Add(middle, 1.6f);
            For(0.5f);
            Assert.IsTrue(plant.HasTrunk);
            return plant;
        }

        /// <summary>
        /// Eats all of a plant that can be eaten.
        /// </summary>
        public void Eat(Plant plant)
        {
            plant.Shrink(plant.Area);
            Grid.NoteEaten(plant);
            Grid.ClearAway(plant);
        }

        /// <summary>
        /// Takes all the nourishment there is out of the ground.
        /// </summary>
        public void Drain()
        {
            foreach (var square in Grid.Squares) Grid.Deplete(square.Corner + Vector2.One, float.MaxValue);
        }
    }

    [TestMethod]
    public void PlantsGetTrunksOnceTheyAreBigEnoughAndTheyNeverShrink()
    {
        Run run = new();
        var rules = run.World.Rules;
        run.Grid.Enrich(middle, 50);
        var plant = run.Add(middle, rules.TrunkFormingRadius * 0.9f);
        run.For(0.5f);
        Assert.IsFalse(plant.HasTrunk);

        while (plant.Radius < rules.TrunkFormingRadius) run.For(0.5f);
        Assert.AreEqual(plant.Radius * rules.TrunkRadiusFraction, plant.TrunkRadius, 0.001f);

        run.For(5);
        var trunk = plant.TrunkRadius;
        Assert.IsGreaterThan(rules.TrunkFormingRadius * rules.TrunkRadiusFraction, trunk);

        plant.Shrink(plant.Area * 0.7f);
        run.For(1);
        Assert.AreEqual(trunk, plant.TrunkRadius);
    }

    [TestMethod]
    public void SmallPlantsAreGoneWhenTheyAreEaten()
    {
        Run run = new();
        var plant = run.Add(middle, 1);
        run.Eat(plant);
        Assert.IsEmpty(run.Grid.At(middle).Plants);
    }

    [TestMethod]
    public void PlantsGrowBackFromTheirTrunksOnMuchLessThanASeedlingNeeds()
    {
        Run run = new();
        var rules = run.World.Rules;
        var plant = run.AddWithTrunk();
        run.Eat(plant);
        run.Drain();

        Assert.IsTrue(plant.IsBare);
        Assert.AreEqual(0, plant.FreshArea);
        Assert.Contains(plant, run.Grid.At(middle).Plants);

        // Spread out, so that it doesn't blend away.
        foreach (var square in run.Grid.Squares) run.Grid.Enrich(square.Corner + Vector2.One, 0.5f);
        Assert.IsLessThan(rules.SeedlingNourishment, run.Grid.At(middle).Nourishment);

        float nourishment() => run.Grid.Squares.Sum(square => square.Nourishment);
        run.For(rules.RegrowthCooldown - 0.4f);
        Assert.IsTrue(plant.IsBare);

        run.For(0.8f);
        Assert.IsFalse(plant.IsBare);
        Assert.AreEqual(1, plant.Freshness);

        // Fast until it's nearly as big as it was, even once there's nothing left to use up.
        run.Drain();
        var full = plant.TrunkRadius / rules.TrunkRadiusFraction;
        run.For((Circle.Area(full) / (rules.PlantGrowthPerSecond * rules.RegrowthSpeed)) - 1);
        Assert.IsGreaterThan(full * 0.9f, plant.Radius);
        Assert.IsTrue(plant.IsGrowing);

        // After that its trunk grows too, no faster than any other, and that does use some.
        run.Grid.Enrich(middle, 20);
        while (plant.Radius < full) run.For(0.2f);
        var before = plant.Area;
        var nourished = nourishment();
        run.For(2);
        Assert.AreEqual(before + (2 * rules.PlantGrowthPerSecond), plant.Area, 0.1f);
        Assert.IsLessThan((nourished * float.Pow(1 - rules.NourishmentFadePerSecond, 2)) - 0.1f, nourishment());
    }

    [TestMethod]
    public void GrowingBackUsesUpSomeOfWhatThereIs()
    {
        float left(float cost)
        {
            Run run = new(("regrowthCost", cost), ("nourishmentFadePerSecond", 0), ("nourishmentLossPerSecond", 0));
            var plant = run.AddWithTrunk();
            run.Eat(plant);
            run.For(5);
            Assert.IsGreaterThan(0.9f, plant.Radius);
            return run.Grid.Squares.Sum(square => square.Nourishment);
        }

        var (free, half, full) = (left(0), left(0.5f), left(1));
        Assert.IsGreaterThan(half + 0.1f, free);
        Assert.AreEqual(2 * (free - half), free - full, 0.01f);
    }

    [TestMethod]
    public void SeedlingsPayToGrow()
    {
        Run run = new(("nourishmentFadePerSecond", 0), ("nourishmentLossPerSecond", 0));
        run.Grid.Enrich(middle, 5);
        var plant = run.Add(middle, 0.5f);
        run.For(5);
        Assert.IsTrue(plant.IsGrowing);
        Assert.IsLessThan(4.95f, run.Grid.Squares.Sum(square => square.Nourishment));

        run.Drain();
        run.For(1);
        Assert.IsTrue(plant.IsDying);
    }

    [TestMethod]
    public void TrunksDieAfterLongEnoughWithoutNourishment()
    {
        Run run = new(("trunkStarvingTime", 20));
        var plant = run.AddWithTrunk();
        run.Eat(plant);
        run.Drain();

        // Twice as fast, since there isn't any at all.
        run.For(run.World.Rules.RegrowthCooldown + 9);
        Assert.IsTrue(plant.IsBare);
        Assert.HasCount(1, run.Grid.At(middle).Plants);

        run.For(2);
        Assert.IsEmpty(run.Grid.At(middle).Plants);
        Assert.AreEqual(0, run.Grid.PlantCount);
    }

    [TestMethod]
    [DataRow(0.5f, 20f)]
    [DataRow(0.9f, 100f)]
    public void TrunksStarveMoreSlowlyTheMoreNourishmentThereIs(float share, float expected)
    {
        // So that what's there stays as it is.
        Run run = new(("trunkStarvingTime", 20), ("nourishmentFadePerSecond", 0), ("nourishmentLossPerSecond", 0), ("nourishmentBlendPerSecond", 0));
        var plant = run.AddWithTrunk();
        run.Eat(plant);
        run.Drain();
        run.Grid.Enrich(middle, run.World.Rules.RegrowthNourishment * share);

        run.For(run.World.Rules.RegrowthCooldown + (expected * 0.95f));
        Assert.IsTrue(plant.IsBare);
        Assert.AreEqual(1, run.Grid.PlantCount);

        run.For(expected * 0.1f);
        Assert.AreEqual(0, run.Grid.PlantCount);
    }

    [TestMethod]
    public void NothingElseGrowsOverTrunks()
    {
        Run run = new(("regrowthCooldown", 1000));
        var plant = run.AddWithTrunk();
        run.Eat(plant);

        var other = run.Add(middle + new Vector2(2, 0), 0.5f);
        run.For(60);
        Assert.IsLessThan(2.01f, other.Extent + plant.TrunkRadius);
    }

    [TestMethod]
    public void BareTrunksStillCountAsPlantCover()
    {
        Run run = new();
        var plant = run.AddWithTrunk();
        var before = run.Grid.At(middle).PlantCover;
        Assert.AreEqual(plant.Area / 100, before, 0.001f, "Trunks under a plant don't cover any more.");

        run.Eat(plant);
        Assert.AreEqual(Circle.Area(plant.TrunkRadius) / 100, run.Grid.At(middle).PlantCover, 0.001f);
    }

    [TestMethod]
    public void TrunksAreNotFood()
    {
        Run run = new(("regrowthCooldown", 1000));
        var plant = run.AddWithTrunk();
        run.Eat(plant);

        Sabpole sabpole = new(run.World, Founders.Create(run.World, new(1)), 1, 1) { Position = middle };
        for (var i = 0; i < 250; i++) sabpole.Live(0.004f);

        Assert.AreEqual(0, sabpole.Body.FoodOverlap);
        Assert.AreEqual(0, sabpole.Body.EatingSpeed);
        Assert.IsTrue(plant.IsBare);
    }

    [TestMethod]
    public void ThereAreNoTrunksWhenTheyReachNoDistance()
    {
        Run run = new(("trunkRadiusFraction", 0));
        run.Grid.Enrich(middle, 20);
        var plant = run.Add(middle, 2);
        run.For(1);
        Assert.IsFalse(plant.HasTrunk);

        run.Eat(plant);
        Assert.AreEqual(0, run.Grid.PlantCount);
    }

    [TestMethod]
    public void PlantsWithTrunksAndTheirTrunksEachGiveSomeNourishmentBack()
    {
        // So that none fades, and it doesn't grow back.
        Run run = new(("trunkStarvingTime", 20), ("nourishmentFadePerSecond", 0), ("nourishmentLossPerSecond", 0), ("regrowthNourishment", 1000));
        var rules = run.World.Rules;
        var plant = run.AddWithTrunk();
        run.Drain();
        plant.StopGrowing();
        var area = plant.Area;

        float nourishment() => run.Grid.Squares.Sum(square => square.Nourishment);

        while (!plant.IsBare) run.For(0.2f);
        var fromTop = area * rules.TrunkedDyingNourishmentPerArea;
        Assert.AreEqual(fromTop, nourishment(), 0.01f);

        while (run.Grid.PlantCount > 0) run.For(0.2f);
        Assert.AreEqual(fromTop + (Circle.Area(plant.TrunkRadius) * rules.DyingTrunkNourishmentPerArea), nourishment(), 0.01f);
    }

    /// <summary>
    /// With the usual drops, currents and seedlings, but no sabpoles to eat any of them.
    /// </summary>
    [TestMethod]
    public void PlantsWithTrunksDoNotSpreadWithoutLimit()
    {
        WorldRules usual = new();
        Run run = new(
            ("seedlingsPerFertileArea", usual.SeedlingsPerFertileArea),
            ("currentSpeed", usual.CurrentSpeed),
            ("currentVariation", usual.CurrentVariation),
            ("eddySpeed", usual.EddySpeed),
            ("nourishmentDropMinPeak", usual.NourishmentDropMinPeak),
            ("nourishmentDropMaxPeak", usual.NourishmentDropMaxPeak));

        float area() => run.Grid.Squares.Sum(square => square.Plants.Sum(plant => plant.Area));

        run.For(1200);
        Assert.IsTrue(run.Grid.Squares.Any(square => square.Plants.Any(plant => plant.HasTrunk)));

        // It goes up and down, but when they do spread they cover nearly twice this by now.
        Assert.IsLessThan(0.01f * Torus.Size.X * Torus.Size.Y, area());
    }
}
