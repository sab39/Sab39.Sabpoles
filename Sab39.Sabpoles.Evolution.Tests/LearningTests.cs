using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class LearningTests
{
    /// <summary>
    /// Has a lot of brains learn for two minutes from the same kind of feelings.
    /// </summary>
    /// <param name="feel">How satisfied one is, given the brain and some chance of its own.</param>
    private static List<Brain> Learn(Func<Brain, Random, float> feel)
        => [.. Enumerable.Range(0, 100).Select(seed =>
        {
            var world = Settings.CreateWorld();
            world.Randomness.Seed(seed);
            Random random = new(seed);

            // One that always matters to how willing it is to eat, and a lot that never do, since nothing's ever sensed here.
            var phenotype = new Phenotype(new(new([])), world).With(new TestMutation("wires", (body, builder) =>
            {
                builder.Connect("on", "eat", 0, 0.3f);
                foreach (var sense in body.GetOrgans<ISense>().Where(sense => sense.Constant is null).ToList()) builder.Connect(sense.Id, "eat", 0, 0.3f);
            }));

            Brain brain = new(world, phenotype.Body);
            for (var i = 0; i < 2400; i++)
            {
                brain.Step();
                brain.Learn(feel(brain, random), 0, 1);
            }

            return brain;
        })];

    private static float GetPush(Brain brain, OrganId connection) => brain.GetState().Connections.Single(each => each.Id == connection).Push;

    [TestMethod]
    public void LearningIsNoMoreThanChanceWhenFeelingsHaveNothingToDoWithIt()
    {
        // Good for a second now and then, by luck.
        var brains = Learn((_, random) => random.NextSingle() < 0.3f ? 1 : -0.2f);

        var pushed = brains.Average(brain => brain.GetState().Connections.Average(each => each.Push * each.Push));
        Assert.IsInRange(0.85f, 1.15f, pushed / brains.Average(brain => brain.Chance));
        Assert.IsInRange(0.03f, 0.065f, brains.Average(brain => brain.Progress!.Value.ShareBeyondChance));
    }

    [TestMethod]
    public void WhatReallyHelpsIsLearnedBeyondChanceAndNothingElseIs()
    {
        // It feels better the more willing to eat it is, and only a second and a half later.
        Dictionary<Brain, Queue<float>> pending = [];
        var brains = Learn((brain, _) =>
        {
            if (!pending.TryGetValue(brain, out var coming)) pending.Add(brain, coming = new(Enumerable.Repeat(0f, 30)));

            coming.Enqueue(brain["eat"]);
            return coming.Dequeue();
        });
        var helpful = ConnectionOrgan.GetId("on", "eat");

        Assert.IsGreaterThan(90, brains.Count(brain => GetPush(brain, helpful) > 2 * float.Sqrt(brain.Chance)));

        var others = brains.SelectMany(brain => brain.GetState().Connections.Where(each => each.Id != helpful).Select(each => each.Push * each.Push / brain.Chance)).ToList();
        Assert.IsInRange(0.8f, 1.2f, others.Average());
    }

    [TestMethod]
    public void NothingIsJudgedUntilItHasBeenTriedOutForLongEnough()
    {
        var world = Settings.CreateWorld();
        world.Randomness.Seed(1);
        var rules = world.Get<BrainSettings>();
        var phenotype = new Phenotype(new(new([])), world).With(new TestMutation("wire", (_, builder) => builder.Connect("on", "eat", 0, 0.3f)));
        Brain brain = new(world, phenotype.Body);

        Brain.State step(int i)
        {
            brain.Learn(i % 2, 0, 1);
            return brain.GetState();
        }

        var steps = (int)(rules.NudgeHold * rules.BrainStepsPerSecond);
        for (var i = 0; i < steps; i++)
        {
            var (_, weight, nudge, push) = step(i).Connections.Single();
            Assert.AreEqual(0, weight);
            Assert.AreEqual(0, push);
            Assert.AreNotEqual(0, nudge);
        }

        for (var i = 0; i < 3; i++) step(i);
        Assert.AreNotEqual(0, brain.GetState().Connections.Single().Push);

        // Never more at once than there's time for.
        for (var i = 0; i < 1000; i++) step(i);
        Assert.IsInRange(12, 13, brain.GetState().Learning!.Trying.Count);
    }

    [TestMethod]
    public void CarriesOnTheSameAfterSaving()
    {
        var brain = Learn((brain, random) => brain["eat"] + random.NextSingle())[0];
        var state = brain.GetState();

        // Less than it takes to start on any more, since those would be different.
        List<(float, float, float)> learn()
        {
            List<(float, float, float)> values = [];
            for (var i = 0; i < 3; i++)
            {
                brain.Learn(i, 0, 1);
                values.AddRange(brain.GetState().Connections.Select(each => (each.Weight, each.Nudge, each.Push)));
                values.Add((brain.Chance, 0, 0));
            }

            return values;
        }

        var expected = learn();
        brain.Restore(state);
        CollectionAssert.AreEqual(expected, learn());
    }
}
