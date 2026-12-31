using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class DyingTests
{
    private const int TickMillis = 4;

    [TestMethod]
    public void KilledSabpolesLeaveCorpsesAndCountAsInjured()
    {
        var session = SabpolesSession.Create(1, "lively", new Dictionary<string, float> { ["founderBatch"] = 24, ["thicketArea"] = 1 });
        session.Init();

        var elapsed = 0L;
        var space = session.CurrentSpace;
        while (space.Population == 0) session.Tick(elapsed += TickMillis);

        var victim = space.Sabpoles.First();
        var (population, corpses) = (space.Population, space.Grid.CorpseCount);
        victim.Hurt(2);
        session.Tick(elapsed += TickMillis);

        Assert.AreEqual(population - 1, space.Population);
        Assert.IsFalse(space.Sabpoles.Contains(victim));
        Assert.AreEqual(corpses + 1, space.Grid.CorpseCount);

        // It still had all its energy, which makes it worth more than if it had starved.
        var corpse = Assert.ContainsSingle(space.Grid.At(victim.Position).Corpses);
        Assert.AreEqual(victim.Radius, corpse.Radius, victim.Radius * 0.01f);
        Assert.IsGreaterThan(0, victim.Energy);

        for (var i = 0; i < 2000 / TickMillis; i++) session.Tick(elapsed += TickMillis);
        Assert.IsGreaterThanOrEqualTo(1, session.History.Latest![Total.DiedInjured]);
    }
}