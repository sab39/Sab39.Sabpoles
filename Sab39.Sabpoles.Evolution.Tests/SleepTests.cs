using System.Numerics;

using Sab39.Sabpoles.Evolution.Claws;
using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Evolution.Sleep;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class SleepTests
{
    private const float Step = 0.05f;

    private static readonly Vector2 here = new(105, 105);

    private readonly World world = Settings.CreateWorld();

    private SleepSettings rules => this.world.Get<SleepSettings>();

    public SleepTests() => this.world.Get<BodySettings>().AgingPerHour = 0;

    /// <summary>
    /// A full-grown sabpole with a stomach, claws out, that's swimming, turning and willing to do anything.
    /// </summary>
    private Sabpole Create(float fullness, float contents, float health = 1)
    {
        var phenotype = new Phenotype(new(new([])), this.world)
            .With(new TestMutation("organs", (body, builder) =>
            {
                var stomach = builder.AddOrgan<StomachOrgan>(StomachOrgan.UniqueId, body, (nameof(StomachOrgan.Size), new(1)), (nameof(StomachOrgan.MeatEatingEfficiency), new(1)), (nameof(StomachOrgan.DigestionSpeed), new(1)));
                builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, stomach);
                builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(1)));
                builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
                var claw = builder.AddOrgan<ClawOrgan>("claw", body, (nameof(ClawOrgan.Direction), new(0)), (nameof(ClawOrgan.Reach), new(1)), (nameof(ClawOrgan.Strength), new(0.5f)));
                builder.AddOrgan<ClawEffector>(ClawEffector.GetId(claw.Id), claw);
                foreach (var effector in new[] { ThrustEffector.UniqueId, ClawEffector.GetId(claw.Id), MotherEffector.UniqueId, FatherEffector.UniqueId, EatEffector.UniqueId }) builder.Connect("on", effector, 100);
            }));

        Sabpole sabpole = new(this.world, phenotype, 1, 1) { Position = here };
        var all = sabpole.UsualCapacity;
        sabpole = new(this.world, new Phenotype(phenotype.Genome, this.world), 1, fullness * all) { Position = here };
        sabpole.Body.Stomach!.Fill(contents, richness: 1);
        this.world.Grid.AddThing(sabpole);
        sabpole.Hurt(1 - health);

        // Long enough for its brain to have said what to do.
        for (var i = 0; i < 3; i++) LiveOnce(sabpole);

        return sabpole;
    }

    private static void LiveOnce(Sabpole sabpole)
    {
        sabpole.Think(Step);
        sabpole.Move(Step);
        sabpole.Live(Step);
    }

    private static void LiveFor(Sabpole sabpole, float seconds)
    {
        for (var i = 0; i < seconds / Step; i++) LiveOnce(sabpole);
    }

    [TestMethod]
    public void OnlyThoseLowOnEnergyWithFoodInTheirStomachsSleep()
    {
        Assert.IsTrue(Create(0.15f, contents: 1).IsAsleep);
        Assert.IsFalse(Create(0.15f, contents: 0).IsAsleep);
        Assert.IsFalse(Create(0.4f, contents: 1).IsAsleep);
    }

    [TestMethod]
    public void WakesOnceItHasEnoughEnergyOrNoMoreFood()
    {
        // More than enough to fill it up.
        var fed = Create(0.15f, contents: 3);
        while (fed.IsAsleep && fed.Age < 1000) LiveOnce(fed);
        Assert.AreEqual(this.rules.WakingEnergy, fed.EnergyFraction, 0.01f);
        Assert.IsGreaterThan(0, fed.Body.Stomach!.Contents);

        var hungry = Create(0.15f, contents: 0.05f);
        while (hungry.IsAsleep && hungry.Age < 1000) LiveOnce(hungry);
        Assert.AreEqual(0, hungry.Body.Stomach!.Contents);
        Assert.IsLessThan(this.rules.WakingEnergy, hungry.EnergyFraction);
    }

    [TestMethod]
    public void NeverFallsAsleepInTheMiddleOfAMeal()
    {
        var hungry = Create(0.1f, contents: 0);
        Corpse corpse = new(this.world, here, 2, 1);
        this.world.Grid.AddCorpse(corpse);

        // Staying where it is, so that it can finish.
        void eat()
        {
            hungry.Position = here;
            LiveOnce(hungry);
        }

        var stomach = hungry.Body.Stomach!;
        eat();
        Assert.IsGreaterThan(0, stomach.Contents);
        while (stomach.GetFullness(hungry) < 0.9f)
        {
            Assert.IsFalse(hungry.IsAsleep);
            Assert.IsLessThan(100, hungry.Age);
            eat();
        }

        // But it does once it's full, even though there's more there.
        for (var i = 0; i < 100; i++) eat();
        Assert.IsFalse(corpse.IsGone);
        Assert.IsTrue(hungry.IsAsleep);

        // Or once there's nothing left to eat.
        var interrupted = Create(0.1f, contents: 0);
        interrupted.Position = here;
        LiveOnce(interrupted);
        Assert.IsFalse(interrupted.IsAsleep);
        this.world.Grid.RemoveCorpse(corpse);
        LiveOnce(interrupted);
        Assert.IsTrue(interrupted.IsAsleep);
    }

    [TestMethod]
    public void DigestsFasterAsleep()
    {
        float digested(float speed)
        {
            this.rules.SleepingDigestion = speed;
            var sleeper = Create(0.15f, contents: 1);
            LiveFor(sleeper, 1);
            Assert.IsTrue(sleeper.IsAsleep);

            return sleeper.Body.Stomach!.Digested;
        }

        Assert.AreEqual(3 * digested(1), digested(3), 0.00001f);
    }

    [TestMethod]
    public void HardlyAnythingHappensWhileItsAsleep()
    {
        var (awake, asleep) = (Create(0.9f, contents: 1), Create(0.15f, contents: 1));
        Assert.IsGreaterThan(0, awake.Thrust);
        Assert.AreEqual(0, asleep.Thrust);
        Assert.AreEqual(0, asleep.Body.WillingnessToEat);
        Assert.AreEqual(0, asleep.Body.ReadinessToMother);
        Assert.AreEqual(0, asleep.Body.ReadinessToFather);

        var child = Founders.Create(this.world, new(1));
        asleep.Body.Conceive(child, 0);
        var outputs = asleep.Brain.Connections.ToList();
        float spent(Sabpole sabpole) => EnergyUses.All.Sum(sabpole.GetSpent);
        var (before, beforeAwake) = (spent(asleep), spent(awake));
        LiveFor(asleep, 10);
        LiveFor(awake, 10);

        Assert.IsTrue(asleep.IsAsleep);
        Assert.AreEqual(0, asleep.Body.Pregnancy!.Elapsed);
        CollectionAssert.AreEqual(outputs, asleep.Brain.Connections.ToList());
        Assert.IsLessThan(0.1f * (spent(awake) - beforeAwake), spent(asleep) - before);
    }

    [TestMethod]
    public void ClawsDoNothingAsleepAndWakingIsNotExtendingThem()
    {
        var sleeper = Create(0.15f, contents: 1);
        var claw = sleeper.Body.GetOrgan<ClawOrgan>()!;
        Assert.AreEqual(0, claw.GetExtension(sleeper));

        Sabpole victim = new(this.world, Founders.Create(this.world, new(1)), 1, 3) { Position = here + new Vector2(2, 0) };
        this.world.Grid.AddThing(victim);
        while (victim.Age < 5) victim.Live(Step);
        LiveFor(sleeper, 5);
        Assert.AreEqual(victim.MaxHealth, victim.Health);

        // Once it's awake, its claw's where it was, so moving it costs nothing. Hurting anybody would.
        this.world.Grid.RemoveThing(victim);
        var moving = ClawOrgan.TakeExertion(new(this.world, sleeper.Body, [claw], sleeper));
        sleeper.Gain(1000);
        LiveFor(sleeper, Step);
        Assert.IsFalse(sleeper.IsAsleep);
        LiveFor(sleeper, Step);
        Assert.AreEqual(1, claw.GetExtension(sleeper), 0.01f);
        Assert.AreEqual(0, moving);
        Assert.AreEqual(0, ClawOrgan.TakeExertion(new(this.world, sleeper.Body, [claw], sleeper)), 0.0001f);
    }

    [TestMethod]
    public void HealsFasterAsleepButStillEndsUpWithMoreEnergy()
    {
        this.world.Get<HealthSettings>().HealingEnergy = 0;
        var (awake, asleep, unhurt) = (Create(0.9f, contents: 1, health: 0.8f), Create(0.15f, contents: 1, health: 0.8f), Create(0.15f, contents: 1));
        var (energy, unhurtEnergy, health, awakeHealth) = (asleep.Energy, unhurt.Energy, asleep.Health, awake.Health);
        foreach (var each in new[] { awake, asleep, unhurt }) LiveFor(each, 10);

        Assert.IsTrue(asleep.IsAsleep);
        Assert.IsGreaterThan(1.1f * (awake.Health - awakeHealth), asleep.Health - health);
        Assert.IsGreaterThan(energy, asleep.Energy);
        Assert.IsGreaterThan(asleep.Energy - energy, unhurt.Energy - unhurtEnergy);
    }

    [TestMethod]
    public void SpendingTheLastOfItsEnergyDoesNotKillItWithFoodInItsStomach()
    {
        var (fed, empty) = (Create(0.5f, contents: 1), Create(0.5f, contents: 0));
        foreach (var each in new[] { fed, empty }) each.Pay(EnergyUse.Birth, each.Energy * 1.1f);

        Assert.IsTrue(empty.IsDead);
        Assert.IsFalse(fed.IsDead);
        Assert.IsLessThan(1, fed.Body.Stomach!.Contents);

        LiveFor(fed, Step);
        Assert.IsTrue(fed.IsAsleep);
    }
}
