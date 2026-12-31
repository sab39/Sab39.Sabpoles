using System.Numerics;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class CurrentsTests
{
    /// <summary>
    /// A world with still water, apart from whatever a test sets moving.
    /// </summary>
    private static World Create(Action<WorldRules> change)
    {
        var world = Settings.CreateWorld();
        world.Seed = 1;
        world.Randomness.Seed(1);

        var rules = world.Rules;
        (rules.CurrentSpeed, rules.CurrentDirection, rules.CurrentVariation, rules.EddySpeed) = (0, 0, 0, 0);
        change(rules);

        return world;
    }

    /// <summary>
    /// Plants in a block of squares, each covering this much of its square.
    /// </summary>
    private static void Plant(World world, int left, int top, int width, int height, float cover)
    {
        var size = world.Grid.SquareSize;
        for (var row = top; row < top + height; row++)
        {
            for (var column = left; column < left + width; column++)
            {
                world.Grid.AddPlant(new(world, new Vector2(column + 0.5f, row + 0.5f) * size, size * float.Sqrt(cover / float.Pi)));
            }
        }
    }

    [TestMethod]
    public void PlantsShelterWhatIsBehindThemFromTheSteadyCurrent()
    {
        var world = Create(rules => rules.CurrentSpeed = 1);
        Plant(world, 20, 20, 3, 5, 0.3f);
        world.Currents.Update(0);

        float speed(int column, int row) => world.Currents[column, row].X;

        Assert.AreEqual(1, speed(15, 22), 0.001f, "In front of them");
        Assert.AreEqual(1, speed(21, 12), 0.001f, "Beside them");
        Assert.AreEqual(1, speed(30, 22), 0.001f, "Far behind them");
        Assert.IsLessThan(0.5f, speed(22, 22), "Among them");
        Assert.IsLessThan(0.6f, speed(23, 22), "Just behind them");
        Assert.IsLessThan(speed(25, 22), speed(23, 22), "Less so further behind");
        Assert.IsLessThan(speed(20, 22), speed(22, 22), "Less so at the front");
    }

    [TestMethod]
    public void PlantsShelterWhatIsBehindThemFromTheVaryingCurrentWhicheverWayItGoes()
    {
        var open = Create(rules => rules.CurrentVariation = 2.5f);
        var planted = Create(rules => rules.CurrentVariation = 2.5f);
        Plant(planted, 20, 20, 5, 5, 0.3f);
        Vector2 plants = new(225, 225);

        HashSet<int> quartersBehind = [];
        var inFront = 0;
        for (var second = 0; second < 600; second += 20)
        {
            foreach (var world in new[] { open, planted }) world.Currents.Update(second * 1000);
            Assert.IsLessThan(0.4f, planted.Currents[22, 22].Length() / open.Currents[22, 22].Length(), $"Among them at {second}");

            foreach (var square in open.Grid.Squares)
            {
                var flow = open.Currents[square.Column, square.Row];
                if (flow.Length() < 0.1f) continue;

                var left = planted.Currents[square.Column, square.Row].Length() / flow.Length();
                var direction = Vector2.Normalize(flow);
                var fromPlants = Torus.Offset(plants, square.Corner + new Vector2(5));
                var behind = Vector2.Dot(fromPlants, direction);
                var aside = float.Abs(Vector2.Dot(fromPlants, new(-direction.Y, direction.X)));

                if (behind is > 40 and < 50 && aside < 8)
                {
                    Assert.IsLessThan(0.9f, left, $"Behind them at {square.Column}, {square.Row} at {second}");
                    quartersBehind.Add((int)float.Floor(float.Atan2(direction.Y, direction.X) / (float.Pi / 2)));
                }
                else if ((behind < 0 && fromPlants.Length() > 60) || fromPlants.Length() > 110)
                {
                    Assert.AreEqual(1, left, 0.001f, $"In front of them or far away at {square.Column}, {square.Row} at {second}");
                    if (behind < 0) inFront++;
                }
            }
        }

        // Or this wouldn't be testing much.
        Assert.IsGreaterThan(1, quartersBehind.Count);
        Assert.IsGreaterThan(0, inFront);
    }

    [TestMethod]
    public void ThicketsThinEnoughForFoundersBlockCurrentsAndHaveEddies()
    {
        var world = Create(rules => (rules.CurrentSpeed, rules.EddySpeed, rules.EddyAmount) = (1, 5, 5));
        Plant(world, 20, 20, 8, 6, 0.02f);

        var hasEddies = false;
        for (var second = 0; second < 60; second++)
        {
            world.Currents.Update(second * 1000);
            hasEddies |= world.Currents.Eddies.All.Count > 0;
        }

        Assert.IsTrue(hasEddies);
        world.Rules.EddySpeed = 0;
        world.Currents.Update(60_000);
        Assert.IsLessThan(0.2f, world.Currents[25, 23].Length());
    }

    [TestMethod]
    public void GapsBetweenPlantsAreStillAmongThem()
    {
        var world = Create(rules => rules.CurrentSpeed = 1);
        Plant(world, 20, 20, 5, 5, 0.3f);
        foreach (var plant in world.Grid[22, 22].Plants.ToList()) world.Grid.RemovePlant(plant);
        world.Currents.Update(0);

        Assert.IsGreaterThan(0.15f, world.Grid[22, 22].PlantDensity);
        Assert.IsLessThan(0.1f, world.Grid[25, 22].PlantDensity);
        Assert.AreEqual(0, world.Grid[27, 22].PlantDensity);
    }

    /// <summary>
    /// How much of the ground plants cover somewhere, without any smoothing but between the middles of squares.
    /// </summary>
    private static float CoverAt(World world, Vector2 position)
    {
        var at = (position / world.Grid.SquareSize) - new Vector2(0.5f);
        var (column, row) = ((int)float.Floor(at.X), (int)float.Floor(at.Y));
        float cover(int across, int down) => world.Grid[column + across, row + down].PlantCover;

        return float.Lerp(float.Lerp(cover(0, 0), cover(1, 0), at.X - column), float.Lerp(cover(0, 1), cover(1, 1), at.X - column), at.Y - row);
    }

    [TestMethod]
    public void EddiesStayAmongDensePlantsAndPointTowardsThem()
    {
        var world = Create(rules => (rules.EddySpeed, rules.EddyAmount) = (5, 5));
        Plant(world, 20, 20, 8, 6, 0.3f);
        Plant(world, 40, 20, 3, 3, 0.3f);

        HashSet<Eddy> seen = [];
        for (var millis = 0; millis < 120_000; millis += 500)
        {
            world.Currents.Update(millis);
            seen.UnionWith(world.Currents.Eddies.All);

            for (var x = 150f; x < 480; x += 3)
            {
                for (var y = 150f; y < 310; y += 3)
                {
                    Vector2 position = new(x, y);
                    var flow = world.Currents.At(position);
                    if (flow.Length() < 0.01f) continue;

                    Assert.IsGreaterThan(0, CoverAt(world, position), $"{position} at {millis}");
                }
            }

            // Each by itself, since where they overlap they can add up to any direction.
            foreach (var eddy in world.Currents.Eddies.All)
            {
                for (var i = 0; i < 100; i++)
                {
                    var (sin, cos) = float.SinCos(i * float.Tau / 100);
                    var position = eddy.Centre + (new Vector2(cos, sin) * eddy.Radius * 0.9f);
                    var flow = eddy.FlowAt(position, millis, world.Rules);
                    if (flow.Length() < 0.01f) continue;

                    Assert.IsGreaterThan(0, CoverAt(world, position + (Vector2.Normalize(flow) * 5)), $"{eddy} from {position}");
                    Assert.IsLessThan(0, Vector2.Dot(flow, new(cos, sin)), "It should spiral in.");
                    Assert.AreEqual(eddy.IsClockwise, Vector2.Dot(flow, new(-sin, cos)) > 0);
                }
            }
        }

        Assert.IsTrue(seen.Any(eddy => eddy.IsWhole), "Some are whole.");
        Assert.IsTrue(seen.Any(eddy => !eddy.IsWhole), "Some are arcs.");
        Assert.IsTrue(seen.Where(eddy => eddy.IsWhole).All(eddy => eddy.Radius <= world.Rules.EddyWholeRadius));
        Assert.IsTrue(seen.Any(eddy => eddy.IsClockwise) && seen.Any(eddy => !eddy.IsClockwise), "They go both ways.");
    }

    [TestMethod]
    public void ArcsEndHeadingTowardsTheMiddleOfTheThicket()
    {
        var world = Create(rules => (rules.EddySpeed, rules.EddyWholeRadius) = (5, 0));
        Plant(world, 20, 20, 12, 12, 0.1f);
        Vector2 middle = new(260, 260);

        // How much each points towards the middle as it ends, from 1 for straight at it to -1 for straight away from it.
        List<float> measure(float inwardness)
        {
            world.Rules.EddyInwardness = inwardness;
            HashSet<Eddy> seen = [];
            for (var second = 0; second < 600; second++)
            {
                world.Currents.Update((long)((inwardness * 1000) + second) * 1000);
                if (second > 30) seen.UnionWith(world.Currents.Eddies.All);
            }

            return [.. seen.Select(eddy =>
            {
                var angle = eddy.Start + (eddy.Sweep * eddy.Sense);
                var end = eddy.Centre + (new Vector2(float.Cos(angle), float.Sin(angle)) * eddy.Radius);
                return Vector2.Dot(Eddy.DirectionAt(angle, eddy.Sense, world.Rules), Vector2.Normalize(Torus.Offset(end, middle)));
            })];
        }

        var anyWay = measure(0);
        var inwards = measure(1);

        Assert.IsGreaterThan(20, inwards.Count);
        Assert.IsGreaterThan(0.8f, inwards.Count(towards => towards > 0) / (float)inwards.Count, $"{inwards.Average()} from {anyWay.Average()}");
        Assert.IsGreaterThan(anyWay.Average() + 0.3f, inwards.Average());
    }

    [TestMethod]
    public void WaterMovesAsAllTheEddiesBetweenThemSayEverywhere()
    {
        var world = Create(rules => (rules.EddySpeed, rules.EddyAmount) = (5, 20));

        // Two of them over the world's edges.
        Plant(world, 20, 20, 12, 12, 0.3f);
        Plant(world, 85, 30, 10, 10, 0.3f);
        Plant(world, 50, 55, 10, 10, 0.3f);

        var moving = 0;
        HashSet<bool> kinds = [];
        for (var second = 0; second < 20; second++)
        {
            // Partway through a second too, since they're only put in their squares once in each.
            foreach (var millis in new[] { second * 1000, (second * 1000) + 700 })
            {
                world.Currents.Update(millis);
                kinds.UnionWith(world.Currents.Eddies.All.Select(eddy => eddy.IsWhole));

                for (var i = 0; i < 3000; i++)
                {
                    var position = i < 1500
                        ? new Vector2(world.Randomness.NextBetween(190, 330), world.Randomness.NextBetween(190, 330))
                        : Torus.Wrap(new(world.Randomness.NextBetween(500, 960), world.Randomness.NextBetween(290, 660)));
                    var expected = world.Currents.Eddies.All.Aggregate(Vector2.Zero, (total, eddy) => total + eddy.FlowAt(position, millis, world.Rules));

                    Assert.IsLessThan(0.0001f, Vector2.Distance(expected, world.Currents.At(position)), $"{position} at {millis}");
                    if (expected != Vector2.Zero) moving++;
                }
            }
        }

        Assert.IsGreaterThan(10_000, moving);
        Assert.HasCount(2, kinds);
    }

    [TestMethod]
    public void ChangingHowMuchPlantsBlockShowsStraightAway()
    {
        var world = Create(rules => (rules.CurrentSpeed, rules.SteadyBlocking) = (1, 0));
        Plant(world, 20, 20, 5, 5, 0.3f);
        world.Currents.Update(0);
        Assert.AreEqual(1, world.Currents[22, 22].X, 0.001f);

        world.Rules.SteadyBlocking = 1;
        world.Currents.Update(4);
        Assert.IsLessThan(0.5f, world.Currents[22, 22].X);
    }

    [TestMethod]
    public void EddiesMoveWhatIsNearThemOnEitherSide()
    {
        WorldRules rules = new();
        foreach (var isWhole in new[] { false, true })
        {
            Eddy eddy = new(new(200, 200), 20, true, -1, 2, isWhole, 1, 0, 10);
            float speed(float distance) => eddy.FlowAt(new(200 + distance, 200), 5000, rules).Length() / rules.EddySpeed;

            Assert.AreEqual(1, speed(20), 0.001f);

            // Inside a whole one it all turns together.
            var inside = 1 - (rules.EddyBreadth * 0.7f);
            if (isWhole) Assert.AreEqual(inside, speed(20 * inside), 0.001f); else Assert.IsGreaterThan(0.6f, speed(20 * inside));

            Assert.IsGreaterThan(0.6f, speed(20 * (1 + (rules.EddyBreadth * 0.7f))));
            Assert.AreEqual(0, speed(20.1f * (1 + rules.EddyBreadth)));
        }
    }

    [TestMethod]
    public void EddiesOnlyOverlapAsMuchAsTheyAreAllowed()
    {
        var world = Create(rules => (rules.EddySpeed, rules.EddyAmount, rules.EddyOverlap) = (5, 20, 0.25f));
        Plant(world, 20, 20, 12, 12, 0.1f);

        var most = 0;
        for (var second = 0; second < 60; second++)
        {
            world.Currents.Update(second * 1000);
            var eddies = world.Currents.Eddies.All;
            most = int.Max(most, eddies.Count);

            for (var i = 0; i < eddies.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    // The later one could take over from the other if that was fading out.
                    if (eddies[j].IsFadingAt(eddies[i].Began)) continue;

                    Assert.IsGreaterThanOrEqualTo(0.749f * (eddies[i].Radius + eddies[j].Radius), Torus.Offset(eddies[i].Centre, eddies[j].Centre).Length());
                }
            }
        }

        Assert.IsGreaterThan(3, most);
    }

    [TestMethod]
    public void EddiesFadeOutWhenTheirPlantsGo()
    {
        var world = Create(rules => (rules.EddySpeed, rules.EddyAmount) = (5, 5));
        Plant(world, 20, 20, 8, 6, 0.3f);
        for (var second = 0; second <= 20; second++) world.Currents.Update(second * 1000);

        var before = world.Currents.Eddies.All;
        Assert.IsNotEmpty(before);
        var strengths = before.Select(eddy => eddy.StrengthAt(20_999)).ToList();

        foreach (var plant in world.Grid.Squares.SelectMany(square => square.Plants).ToList()) world.Grid.RemovePlant(plant);
        world.Currents.Update(21_000);

        // None of them jumps, and none gets any stronger.
        foreach (var eddy in world.Currents.Eddies.All)
        {
            Assert.IsTrue(strengths.Any(strength => float.Abs(strength - eddy.StrengthAt(21_000)) < 0.01f));
            Assert.IsLessThanOrEqualTo(eddy.StrengthAt(21_000), eddy.StrengthAt(21_500));
        }

        for (var second = 22; second <= 31; second++) world.Currents.Update(second * 1000);
        Assert.IsEmpty(world.Currents.Eddies.All);
    }

    [TestMethod]
    public void EddiesGoTheSameWayAsOthersNearby()
    {
        float shareAgreeing(float agreement)
        {
            var world = Create(rules => (rules.EddySpeed, rules.EddyAmount, rules.EddyAgreement) = (5, 5, agreement));
            Plant(world, 20, 20, 8, 6, 0.3f);

            List<float> shares = [];
            for (var second = 0; second <= 300; second++)
            {
                world.Currents.Update(second * 1000);
                if (world.Currents.Eddies.All is { Count: > 0 } eddies) shares.Add(float.Abs((float)eddies.Average(eddy => eddy.Sense)));
            }

            return shares.Average();
        }

        Assert.IsGreaterThan(shareAgreeing(0) + 0.2f, shareAgreeing(1));
    }

    [TestMethod]
    public void CrowdsMakeEddiesWeakerAndFewer()
    {
        // How many there are at a time, and how strong they are.
        (float Count, float Vigour) measure(int crowd)
        {
            var world = Create(rules => (rules.EddySpeed, rules.EddyAmount, rules.EddyHalvingCrowd) = (5, 5, 10));
            Plant(world, 20, 20, 12, 12, 0.3f);
            Random random = new(1);

            // This many for every 1,000 square units, all over the thicket and for as far round it as counts.
            for (var row = 14; row < 38; row++)
            {
                for (var column = 14; column < 38; column++)
                {
                    for (var i = 0; i < crowd; i++)
                    {
                        if (((column + row + i) % 10) != 0) continue;

                        world.Grid.AddThing(new Sabpole(world, Founders.Create(world, random), 1, 1) { Position = new Vector2(column + 0.5f, row + 0.5f) * 10 });
                    }
                }
            }

            List<int> counts = [];
            HashSet<Eddy> seen = [];
            for (var second = 0; second < 300; second++)
            {
                world.Currents.Update(second * 1000);
                counts.Add(world.Currents.Eddies.All.Count);
                seen.UnionWith(world.Currents.Eddies.All);
            }

            return ((float)counts.Average(), seen.Average(eddy => eddy.Vigour));
        }

        var alone = measure(0);
        var crowded = measure(10);

        Assert.AreEqual(1, alone.Vigour, 0.1f);
        Assert.AreEqual(0.5f, crowded.Vigour, 0.08f);
        Assert.IsLessThan(alone.Count * 0.8f, crowded.Count);
        Assert.IsGreaterThan(0, crowded.Count);
    }
}
