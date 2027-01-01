using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class HealthTests
{
    private const float Step = 0.1f;

    private readonly World world = Settings.CreateWorld();

    private HealthSettings rules => this.world.Get<HealthSettings>();

    /// <summary>
    /// A sabpole that's full grown and full of energy, or as full as this says.
    /// </summary>
    private Sabpole Create(float fullness = 1)
    {
        var founder = Founders.Create(this.world, new(1));
        var radius = founder.Body.AdultRadius.Value;
        return new(this.world, founder, radius, fullness * this.world.Get<BodySettings>().EnergyPerArea * Circle.Area(radius));
    }

    private static void LiveFor(Sabpole sabpole, float seconds)
    {
        for (var i = 0; i < seconds / Step; i++) sabpole.Live(Step);
    }

    [TestMethod]
    public void AgingIsTheMostHealthThereCanBe()
    {
        this.world.Get<BodySettings>().AgingPerHour = 3600;
        var sabpole = Create();
        Assert.AreEqual(1, sabpole.Health);

        LiveFor(sabpole, 1);

        Assert.AreEqual(float.Exp(-sabpole.Wear), sabpole.Health, 0.0001f);
        Assert.AreEqual(sabpole.Aging, sabpole.CostFactor, 0.0001f);
        Assert.IsLessThan(0.5f, sabpole.Health);

        // None of that counts as being hurt.
        Assert.AreEqual(0, sabpole.Injury);
        Assert.AreEqual(0, sabpole.Body.Satisfaction, 0.0001f);
    }

    [TestMethod]
    public void HealsAtTheCostOfEnergyNoDearerForBeingHurt()
    {
        var sabpole = Create();
        sabpole.Hurt(0.8f);
        Assert.AreEqual(0.2f, sabpole.Health, 0.0001f);

        // So that what it's spending on everything else hardly matters.
        this.rules.HealingHalvingExertion = 1000;
        LiveFor(sabpole, this.rules.HealingTime * 0.25f);

        Assert.AreEqual(0.45f, sabpole.Health, 0.01f);
        Assert.AreEqual(this.rules.HealingCostPerArea * sabpole.Area * (sabpole.Health - 0.2f), sabpole.GetSpent(EnergyUse.Healing), 0.01f);

        // That doesn't count towards aging.
        Assert.IsLessThan(this.rules.HealingCostPerArea * 0.25f / 2, sabpole.Exertion * this.world.Get<BodySettings>().EnergyPerArea);
    }

    [TestMethod]
    public void HealsSlowerTheMoreItSpendsOnEverythingElse()
    {
        float healed(float spending)
        {
            var sabpole = Create();
            this.world.Get<BodySettings>().RestingCostPerArea = spending;
            sabpole.Hurt(0.2f);
            LiveFor(sabpole, 5);

            return sabpole.Health - 0.8f;
        }

        var (least, more, most) = (healed(0), healed(0.001f), healed(0.01f));
        Assert.IsGreaterThan(more, least);
        Assert.IsGreaterThan(1.3f * most, more);
        Assert.IsGreaterThan(0, most);
    }

    [TestMethod]
    public void OnlyHealsWithEnoughEnergy()
    {
        var sabpole = Create(this.rules.HealingEnergy * 0.95f);
        sabpole.Hurt(0.5f);
        LiveFor(sabpole, 5);

        Assert.AreEqual(0.5f, sabpole.Health, 0.0001f);
        Assert.AreEqual(0, sabpole.GetSpent(EnergyUse.Healing));
    }

    [TestMethod]
    public void NeverHealsPastWhatItsAgeAllows()
    {
        this.world.Get<BodySettings>().AgingPerHour = 36;
        this.rules.HealingTime = 1;
        var sabpole = Create();
        sabpole.Hurt(0.3f);
        LiveFor(sabpole, 10);

        Assert.AreEqual(sabpole.MaxHealth, sabpole.Health);
        Assert.AreEqual(0, sabpole.Injury);
    }

    [TestMethod]
    public void DiesWithNoHealth()
    {
        var sabpole = Create();
        sabpole.Hurt(2);

        Assert.AreEqual(0, sabpole.Health);
        Assert.IsTrue(sabpole.IsDead);
        Assert.IsGreaterThan(0, sabpole.Energy);
    }

    [TestMethod]
    public void BeingHurtFeelsMuchWorseThanHealingFeelsGood()
    {
        var sabpole = Create();
        var before = sabpole.Body.Satisfaction;
        sabpole.Hurt(0.15f);
        var hurt = sabpole.Body.Satisfaction;

        // Until only being injured and healing are left to feel.
        LiveFor(sabpole, this.rules.HealingTime * 0.05f);
        var healing = sabpole.Body.Satisfaction + (sabpole.Injury * this.rules.InjuredDissatisfaction);

        Assert.IsGreaterThan(0, healing);
        Assert.IsGreaterThan(3 * healing, before - hurt);
    }

    [TestMethod]
    public void OnlyBeingBadlyHurtIsAgony()
    {
        var sabpole = Create();
        sabpole.Hurt(this.rules.AgonizingInjury * 0.9f);
        Assert.AreEqual(0, sabpole.Body.Agony);

        sabpole.Hurt(this.rules.AgonizingInjury * 0.6f);
        Assert.IsInRange(0.1f, this.rules.AgonyDissatisfaction, sabpole.Body.Agony);
    }

    /// <summary>
    /// With every weight's nudges kept or undone by how things feel, what's learned while nothing changes is only from agony.
    /// </summary>
    [TestMethod]
    public void NeverGetsUsedToAgony()
    {
        float learned(float agony)
        {
            this.world.Randomness.Seed(1);
            this.world.Get<BrainSettings>().KeptNudgeFraction = 0;
            Brain brain = new(this.world, Founders.Create(this.world, new(1)).Connect("blank", ("energy", "eat", 0.5f)).Body);
            var connection = brain.Connections.First();
            for (var i = 0; i < 2000; i++) brain.Learn(-0.3f, agony, 1);

            return float.Abs(brain.Connections.First().Weight - connection.Weight);
        }

        Assert.AreEqual(0, learned(0));
        Assert.IsGreaterThan(0, learned(0.3f));
    }
}