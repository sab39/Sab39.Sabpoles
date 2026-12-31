using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class LivingTests
{
    private const float Tick = 0.004f;

    private static Sabpole CreateWithTail(float energy = 5)
    {
        var world = Settings.CreateWorld();
        world.Randomness.Seed(1);
        (world.Rules.CurrentSpeed, world.Rules.CurrentVariation, world.Rules.EddySpeed) = (0, 0, 0);

        Random random = new(1);
        var phenotype = Founders.Create(world, random).With(new TestMutation("tail", (body, builder) =>
        {
            builder.AddOrgan<TailOrgan>(TailOrgan.UniqueId, body, (nameof(TailOrgan.Length), new(TailOrgan.Shortest)));
            builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
            builder.Connect("plants", ThrustEffector.UniqueId, -0.3f);
        }));

        return new(world, phenotype, phenotype.Body.AdultRadius.Value, energy);
    }

    /// <summary>
    /// Runs a sabpole until it first pays for anything.
    /// </summary>
    /// <returns>How many ticks that took.</returns>
    private static int RunUntilPaid(Sabpole sabpole, Action<int> beforeTick)
    {
        for (var tick = 1; ; tick++)
        {
            beforeTick(tick);
            sabpole.Think(Tick);
            sabpole.Move(Tick);
            if (sabpole.Live(Tick)) return tick;
        }
    }

    [TestMethod]
    public void PaysJustBeforeItsBrainSteps()
    {
        var sabpole = CreateWithTail();
        var energy = sabpole.Energy;

        Assert.AreEqual(12, RunUntilPaid(sabpole, _ => Assert.AreEqual(energy, sabpole.Energy)));
        Assert.IsLessThan(energy, sabpole.Energy);
        Assert.AreEqual(12 * Tick, sabpole.Age, 0.0001f);

        // The brain steps in the very next tick.
        var due = sabpole.ThinkingDue;
        sabpole.Think(Tick);
        Assert.IsLessThan(due, sabpole.ThinkingDue);
    }

    [TestMethod]
    public void EffortCostsTheSameWheneverItHappens()
    {
        // On a plant, where it holds still, it has to push hard against being knocked, but only for one tick.
        static float spend(int knockedAt)
        {
            var sabpole = CreateWithTail();
            sabpole.World.Grid.AddPlant(new(sabpole.World, sabpole.Position, 5));
            for (var i = 0; i < 5; i++) RunUntilPaid(sabpole, _ => sabpole.Velocity = Vector2.Zero);
            Assert.IsGreaterThan(0, sabpole.Holding);

            var before = sabpole.GetSpent(ThrustEffector.Swimming);
            RunUntilPaid(sabpole, tick => sabpole.Velocity = tick == knockedAt ? new(5, 0) : Vector2.Zero);

            return sabpole.GetSpent(ThrustEffector.Swimming) - before;
        }

        var never = spend(0);
        var last = spend(12);

        Assert.IsGreaterThan(never * 1.05f, last);
        Assert.AreEqual(last, spend(1), last * 0.001f);
        Assert.AreEqual(last, spend(6), last * 0.001f);
    }

    [TestMethod]
    public void HowPlentifulEnergyIsOnlyChangesWhatEatingGives()
    {
        static Sabpole live(float energyMultiplier)
        {
            // Hungry enough not to get full.
            var sabpole = CreateWithTail(energy: 1);
            var world = sabpole.World;
            world.Rules.EnergyMultiplier = energyMultiplier;
            world.Grid.AddPlant(new(world, sabpole.Position, 3));
            RunUntilPaid(sabpole, _ => { });

            return sabpole;
        }

        var (usual, scarce) = (live(1), live(0.1f));

        Assert.IsGreaterThan(0, usual.Eaten);
        Assert.AreEqual(usual.Eaten * 0.1f, scarce.Eaten, usual.Eaten * 0.001f);
        Assert.AreEqual(usual.Capacity, scarce.Capacity);
        foreach (var use in EnergyUses.All) Assert.AreEqual(usual.GetSpent(use), scarce.GetSpent(use), use.Name);
    }

    [TestMethod]
    public void SlowBrainsStillPayTenTimesASecond()
    {
        var sabpole = CreateWithTail();
        sabpole.World.Get<Brains.BrainSettings>().BrainStepsPerSecond = 1;

        Assert.AreEqual(0.1f, RunUntilPaid(sabpole, _ => { }) * Tick, Tick);
    }
}
