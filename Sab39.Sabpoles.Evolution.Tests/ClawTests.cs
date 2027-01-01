using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Claws;
using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class ClawTests
{
    private const float Step = 0.05f;

    private static readonly Vector2 here = new(105, 105);

    private readonly World world = Settings.CreateWorld();

    private ClawSettings rules => this.world.Get<ClawSettings>();

    // So that nobody recovers, or is any the less healthy for being old enough.
    public ClawTests() => (this.world.Get<HealthSettings>().HealingEnergy, this.world.Get<BodySettings>().AgingPerHour) = (1, 0);

    /// <summary>
    /// A sabpole facing right that's old enough for claws to matter.
    /// </summary>
    /// <param name="offset">Where it is from <see cref="here"/>.</param>
    /// <param name="extension">What always goes to its claw's effector, or null if it has none.</param>
    /// <param name="radius">How big it is.</param>
    private Sabpole Add(Vector2 offset, float? extension = null, float radius = 1)
    {
        Phenotype phenotype = new(new(new([])), this.world);
        if (extension is { } will)
        {
            phenotype = phenotype.With(new TestMutation("claw", (body, builder) =>
            {
                var claw = builder.AddOrgan<ClawOrgan>("claw", body, (nameof(ClawOrgan.Direction), new(0)), (nameof(ClawOrgan.Reach), new(1)), (nameof(ClawOrgan.Strength), new(0.5f)));
                builder.AddOrgan<ClawEffector>(ClawEffector.GetId(claw.Id), claw);
                builder.Connect("on", ClawEffector.GetId(claw.Id), will);
            }));
        }

        Sabpole sabpole = new(this.world, phenotype, radius, 3) { Position = here + offset };
        this.world.Grid.AddThing(sabpole);
        sabpole.Restore(1, age: 10, 0, 0, 0, 3, 0, 0, null, false, _ => 0);

        return sabpole;
    }

    private static void Act(Sabpole sabpole, float seconds = Step) => ((IActiveOrgan)sabpole.Body.GetOrgan<ClawOrgan>()!).Act(sabpole, seconds);

    /// <summary>
    /// How much health a claw held still takes from somebody touching it.
    /// </summary>
    private float GetDamage(float will)
    {
        var (attacker, victim) = (Add(Vector2.Zero, will), Add(new(2, 0)));
        Act(attacker);
        this.world.Grid.RemoveThing(attacker);
        this.world.Grid.RemoveThing(victim);

        Assert.AreEqual(1, attacker.Health);
        return 1 - victim.Health;
    }

    [TestMethod]
    public void HowMuchTheyHurtGoesUpMuchFasterThanHowFarTheyAreExtended()
    {
        var (withdrawn, half, full) = (GetDamage(-100), GetDamage(0), GetDamage(100));

        Assert.AreEqual(0, withdrawn);
        Assert.IsGreaterThan(0, half);
        Assert.IsGreaterThan(8 * half, full);
    }

    [TestMethod]
    public void OnlyThoseInReachAreHurtTheBiggerTheLess()
    {
        var attacker = Add(Vector2.Zero, 100);
        var (ahead, behind, far, big) = (Add(new(2, 0)), Add(new(-2, 0)), Add(new(3.1f, 0)), Add(new(0, 2), radius: 1.5f));
        Act(attacker);

        Assert.IsLessThan(1, ahead.Health);
        Assert.AreEqual(1, behind.Health);
        Assert.AreEqual(1, far.Health);
        Assert.IsGreaterThan(ahead.Health, big.Health);
        Assert.IsLessThan(1, big.Health);
    }

    [TestMethod]
    public void NewbornsNeitherHurtNorAreHurt()
    {
        var (attacker, victim) = (Add(Vector2.Zero, 100), Add(new(2, 0)));
        var safe = this.rules.ClawlessTime * 0.9f;

        victim.Restore(1, safe, 0, 0, 0, 3, 0, 0, null, false, _ => 0);
        Act(attacker);
        Assert.AreEqual(1, victim.Health);

        victim.Restore(1, 10, 0, 0, 0, 3, 0, 0, null, false, _ => 0);
        attacker.Restore(1, safe, 0, 0, 0, 3, 0, 0, null, false, _ => 0);
        Act(attacker);
        Assert.AreEqual(1, victim.Health);

        attacker.Restore(1, 10, 0, 0, 0, 3, 0, 0, null, false, _ => 0);
        Act(attacker);
        Assert.IsLessThan(1, victim.Health);
    }

    [TestMethod]
    public void ExtendingHurtsMoreAndWithdrawingLess()
    {
        float damage(float before)
        {
            var (attacker, victim) = (Add(Vector2.Zero, 0.5f), Add(new(2, 0)));
            var claw = attacker.Body.GetOrgan<ClawOrgan>()!;
            foreach (var state in claw.Type.State.Where(state => state.Name == "lastExtension")) state.Set(claw, before);
            Act(attacker);
            this.world.Grid.RemoveThing(attacker);
            this.world.Grid.RemoveThing(victim);

            return 1 - victim.Health;
        }

        var extension = (float.Tanh(0.5f) + 1) / 2;
        var still = damage(extension);
        Assert.IsGreaterThan(0, still);
        Assert.AreEqual(still * (1 + (0.1f * this.rules.ClawLungeTime / Step)), damage(extension - 0.1f), still * 0.01f);
        Assert.IsLessThan(still, damage(extension + 0.02f));
        Assert.AreEqual(0, damage(1));
    }

    [TestMethod]
    public void TheyCostMuchMoreThanEyesAndMoreTheStrongerAndTheFurtherExtended()
    {
        float upkeep(float strength, float? will = null)
        {
            var phenotype = new Phenotype(new(new([])), this.world).With(new TestMutation("claw", (body, builder) =>
            {
                var claw = builder.AddOrgan<ClawOrgan>("claw", body, (nameof(ClawOrgan.Direction), new(0)), (nameof(ClawOrgan.Reach), new(this.rules.NewClawReach)), (nameof(ClawOrgan.Strength), new(strength)));
                builder.AddOrgan<ClawEffector>(ClawEffector.GetId(claw.Id), claw);
                if (will is { } always) builder.Connect("on", ClawEffector.GetId(claw.Id), always);
            }));

            Sabpole? sabpole = will is null ? null : new(this.world, phenotype, 1, 1);
            return ClawOrgan.GetUpkeep(new(this.world, phenotype.Body, [phenotype.Body.GetOrgan<ClawOrgan>()!], sabpole)).PerArea;
        }

        var eye = this.world.Get<BodySettings>().RestingCostPerArea * this.world.Get<Vision.VisionSettings>().EyeUpkeep;
        Assert.IsGreaterThan(2 * eye, upkeep(this.rules.NewClawStrength));
        Assert.IsGreaterThan(2.5f * upkeep(1), upkeep(2));
        Assert.IsGreaterThan(2 * upkeep(1, will: -100), upkeep(1, will: 100));
    }

    [TestMethod]
    public void MovingThemCostsEnergy()
    {
        var sabpole = Add(Vector2.Zero, 0.5f);
        var claw = sabpole.Body.GetOrgan<ClawOrgan>()!;
        Act(sabpole);
        Assert.AreEqual(0, ClawOrgan.TakeExertion(new(this.world, sabpole.Body, [claw], sabpole)));

        claw.Type.State.Single(state => state.Name == "lastExtension").Set(claw, 0);
        Act(sabpole);
        Assert.IsGreaterThan(0, ClawOrgan.TakeExertion(new(this.world, sabpole.Body, [claw], sabpole)));
        Assert.AreEqual(0, ClawOrgan.TakeExertion(new(this.world, sabpole.Body, [claw], sabpole)));
    }

    [TestMethod]
    public void MovingThemFasterCostsMoreAltogether()
    {
        float cost(int steps)
        {
            var sabpole = Add(Vector2.Zero, 100);
            var claw = sabpole.Body.GetOrgan<ClawOrgan>()!;
            var before = claw.Type.State.Single(state => state.Name == "lastExtension");

            // All the way, in this many equal parts.
            for (var i = 0; i < steps; i++)
            {
                before.Set(claw, 1 - (1f / steps));
                Act(sabpole);
            }

            // So that there's nobody there for the next to hurt, which would cost it as well.
            this.world.Grid.RemoveThing(sabpole);
            return ClawOrgan.TakeExertion(new(this.world, sabpole.Body, [claw], sabpole));
        }

        Assert.AreEqual(4 * cost(4), cost(1), cost(1) * 0.01f);
    }

    [TestMethod]
    public void HurtingCostsByHowMuchHealthItReallyTook()
    {
        var (attacker, victim) = (Add(Vector2.Zero, 100), Add(new(2, 0)));
        var claw = attacker.Body.GetOrgan<ClawOrgan>()!;
        float cost() => ClawOrgan.TakeExertion(new(this.world, attacker.Body, [claw], attacker)) * attacker.Area;

        Act(attacker);
        Assert.AreEqual(this.rules.ClawHarmCostPerArea * victim.Area * (1 - victim.Health), cost(), 0.0001f);
        Assert.AreEqual(0, cost());

        // Far more than enough to kill it only costs for what it had left.
        var left = victim.Health;
        Act(attacker, seconds: 1000);
        Assert.IsTrue(victim.IsDead);
        Assert.AreEqual(this.rules.ClawHarmCostPerArea * victim.Area * left, cost(), 0.0001f);
    }

    [TestMethod]
    public void HurtingShowsForAMomentTheBiggerTheWorse()
    {
        var splashes = this.world.Splashes;
        var (attacker, victim) = (Add(Vector2.Zero, 100), Add(new(2, 0)));

        Act(attacker, seconds: 0.01f);
        var light = Assert.ContainsSingle(splashes.All).Radius;
        splashes.Advance(Splash.Duration / 2);
        Assert.HasCount(1, splashes.All);
        splashes.Advance(Splash.Duration);
        Assert.IsEmpty(splashes.All);

        Act(attacker, seconds: 1000);
        Assert.IsGreaterThan(light, Assert.ContainsSingle(splashes.All).Radius);

        // Nothing more comes off once it's dead.
        Assert.IsTrue(victim.IsDead);
        Act(attacker);
        Assert.HasCount(1, splashes.All);
    }

    /// <summary>
    /// Or there'd be nothing for a carnivore to gain by turning into a predator.
    /// </summary>
    [TestMethod]
    public void KillingIsWorthMuchMoreThanItCostsAndThanFindingThemDead()
    {
        var meat = this.world.Get<Eating.MeatSettings>();
        var (attacker, victim) = (Add(Vector2.Zero, 100), Add(new(2, 0)));
        var starved = new Sabpole(this.world, new(new(new([])), this.world), 1, 0).LeaveCorpse();
        var killed = victim.LeaveCorpse();
        Assert.IsGreaterThan(2 * starved.Meat, killed.Meat);

        Act(attacker, seconds: 1000);
        var cost = ClawOrgan.TakeExertion(new(this.world, attacker.Body, [attacker.Body.GetOrgan<ClawOrgan>()!], attacker)) * attacker.Area;
        var stomachful = meat.NewStomachSize * meat.StomachEnergy * attacker.Area;
        Assert.IsGreaterThan(0, cost);
        Assert.IsLessThan(stomachful / 10, cost);
        Assert.IsGreaterThan(5 * meat.NewStomachSize * attacker.Area, killed.Meat * meat.MeatFilling * this.world.Rules.EnergyMultiplier);
    }

    [TestMethod]
    public void NewOnesAreMostlyEitherSideOfTheFrontButCanBeAnywhere()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random);
        List<float> directions = [.. Enumerable.Range(0, 400).Select(_ => founder.Mutate<GainClawMutation>(SabpoleBody.UniqueId, random).Body.GetOrgan<ClawOrgan>()!.Direction.Value)];

        Assert.IsGreaterThan(0.5f, directions.Count(direction => float.Abs(float.Abs(direction) - GainClawMutation.LikeliestAngle) < 15) / 400f);
        Assert.IsInRange(0.4f, 0.6f, directions.Count(direction => direction < 0) / 400f);
        Assert.IsTrue(directions.Any(direction => float.Abs(direction) > 150));
        Assert.IsTrue(directions.Any(direction => float.Abs(direction) < 10));
    }

    [TestMethod]
    public void ClawsCanBeGainedAndLost()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random);
        var two = founder.Mutate<GainClawMutation>(SabpoleBody.UniqueId, random).Mutate<GainClawMutation>(SabpoleBody.UniqueId, random);
        var claws = two.Body.GetOrgans<ClawOrgan>().ToList();
        Assert.HasCount(2, claws);
        Assert.IsTrue(two.Body.GetOrgans<ConnectionOrgan>().Any(connection => connection.Target == ClawEffector.GetId(claws[0].Id) && connection.IsBlank));

        // Resting half extended, with nothing but blank wires.
        Sabpole sabpole = new(this.world, two, 1, 1);
        Assert.AreEqual(0.5f, sabpole.Body.GetOrgans<ClawOrgan>().First().GetExtension(sabpole));

        var one = two.Mutate<LoseClawMutation>(claws[0].Id, random);
        Assert.AreEqual(claws[1].Id, Assert.ContainsSingle(one.Body.GetOrgans<ClawOrgan>()).Id);
    }
}