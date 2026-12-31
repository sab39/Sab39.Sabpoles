using System.Numerics;

using Sab39.Sabpoles.Evolution;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class NourishmentTests
{
    private static readonly Vector2 here = new(105, 105);
    private static readonly Vector2 elsewhere = new(305, 305);

    [TestMethod]
    public void EachSquareOnlyGetsSoMuchFromHoweverManyLiveInIt()
    {
        var world = Settings.CreateWorld();
        var rules = world.Rules;
        (rules.NourishmentFadePerSecond, rules.NourishmentLossPerSecond, rules.NourishmentBlendPerSecond) = (0, 0, 0);

        // For long enough that what it starts out able to have hardly counts.
        var each = rules.PresenceNourishmentCap / 2;
        for (var step = 0; step < 5000; step++)
        {
            for (var i = 0; i < 20; i++) world.Grid.EnrichByLiving(here, each * 0.2f);
            world.Grid.EnrichByLiving(elsewhere, each * 0.2f);
            world.Grid.StepNourishment(0.2f);
        }

        Assert.AreEqual(each * 1000, world.Grid.At(elsewhere).Nourishment, each * 5, "One by itself leaves all it can.");
        Assert.AreEqual(rules.PresenceNourishmentCap * 1000, world.Grid.At(here).Nourishment, rules.PresenceNourishmentCap * 30, "A crowd only leaves as much as the square can have.");
    }

    [TestMethod]
    public void EachSquareOnlyGetsSoMuchFromDeathsUntilItsHadTimeToForget()
    {
        var world = Settings.CreateWorld();
        var rules = world.Rules;
        (rules.NourishmentFadePerSecond, rules.NourishmentLossPerSecond, rules.NourishmentBlendPerSecond) = (0, 0, 0);

        world.Grid.EnrichByDying(here, rules.DeathNourishmentCap * 0.6f);
        Assert.AreEqual(rules.DeathNourishmentCap * 0.6f, world.Grid.At(here).Nourishment, 0.001f);

        for (var i = 0; i < 5; i++) world.Grid.EnrichByDying(here, rules.DeathNourishmentCap);
        Assert.AreEqual(rules.DeathNourishmentCap, world.Grid.At(here).Nourishment, 0.001f);

        world.Grid.StepNourishment(rules.DeathNourishmentCapTime * 10);
        world.Grid.EnrichByDying(here, rules.DeathNourishmentCap);
        Assert.AreEqual(rules.DeathNourishmentCap * 2, world.Grid.At(here).Nourishment, 0.01f);
    }

    [TestMethod]
    public void HardlyAnyNourishmentGoesAltogetherButMuchOfItHardlyNotices()
    {
        var world = Settings.CreateWorld();
        var rules = world.Rules;
        rules.NourishmentBlendPerSecond = 0;
        Vector2 little = new(105, 105);
        Vector2 much = new(505, 305);
        world.Grid.Enrich(little, 0.05f);
        world.Grid.Enrich(much, 5);

        const int seconds = 60;
        for (var i = 0; i < seconds * 5; i++) world.Grid.StepNourishment(0.2f);

        Assert.AreEqual(0, world.Grid.At(little).Nourishment);

        var faded = 5 * float.Pow(1 - rules.NourishmentFadePerSecond, seconds);
        Assert.IsLessThan(faded, world.Grid.At(much).Nourishment);
        Assert.IsGreaterThan(faded * 0.95f, world.Grid.At(much).Nourishment);
    }
}
