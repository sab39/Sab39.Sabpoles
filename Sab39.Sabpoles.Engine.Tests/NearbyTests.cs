using System.Numerics;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class NearbyTests
{
    private static World CreateWithPlants(float squareSize, int count = 3000)
    {
        var world = Settings.CreateWorld();
        world.Randomness.Seed(1);
        world.Rules.GridSquareSize = squareSize;
        for (var i = 0; i < count; i++) world.Grid.AddPlant(new(world, new Vector2(world.Randomness.NextSingle(), world.Randomness.NextSingle()) * Torus.Size, 1));

        return world;
    }

    [TestMethod]
    [DataRow(10f, 33f)]
    [DataRow(10f, 0.6f)]
    [DataRow(10f, 290f, DisplayName = "Nearly halfway round")]
    [DataRow(7f, 33f, DisplayName = "The last squares hang over the edges")]
    public void FindsEveryPlantInReachTheShortWayRoundTheWorld(float squareSize, float reach)
    {
        var world = CreateWithPlants(squareSize);
        var plants = world.Grid.Squares.SelectMany(square => square.Plants).ToList();

        // The corners and edges, where it wraps, and the middle.
        foreach (var x in new[] { 0, 0.5f, 450, 899.5f })
        {
            foreach (var y in new[] { 0, 0.5f, 300, 599.5f })
            {
                Vector2 position = new(x, y);
                HashSet<Plant> found = [];
                foreach (var (plant, offset) in world.Grid.PlantsNear(position, reach))
                {
                    Assert.IsLessThan(0.001f, Vector2.Distance(Torus.Offset(position, plant.Position), offset), $"From {position} to {plant.Position}");
                    if (offset.Length() < reach) Assert.IsTrue(found.Add(plant), "Only once");
                }

                Assert.HasCount(plants.Count(plant => Torus.Offset(position, plant.Position).Length() < reach), found, $"From {position}");
            }
        }
    }

    [TestMethod]
    public void AReachPastTheWholeWorldFindsEverySquareOnce()
    {
        var grid = CreateWithPlants(10).Grid;

        List<GridSquare> found = [];
        foreach (var square in grid.Near(new(5, 5), 5000)) found.Add(square);

        Assert.HasCount(grid.Squares.Count, found);
        Assert.HasCount(grid.Squares.Count, found.Distinct().ToList());
    }

    [TestMethod]
    [DataRow(10f, 2.4f)]
    [DataRow(10f, 25f)]
    [DataRow(7f, 9f, DisplayName = "The last squares hang over the edges")]
    public void GoingThroughSquaresFindsEachPairOnce(float squareSize, float reach)
    {
        var grid = CreateWithPlants(squareSize, 1500).Grid;

        HashSet<(Plant, Plant)> found = [];
        foreach (var square in grid.Squares)
        {
            for (var i = 0; i < square.Plants.Count; i++)
            {
                for (var j = 0; j < i; j++) Assert.IsTrue(found.Add((square.Plants[i], square.Plants[j])));
            }

            foreach (var (other, offset) in grid.SquaresAfter(square, reach))
            {
                Assert.IsLessThan(0.001f, Vector2.Distance(offset + new Vector2(0.5f), Torus.Offset(square.Corner, other.Corner + new Vector2(0.5f))));
                foreach (var first in square.Plants)
                {
                    foreach (var second in other.Plants) Assert.IsTrue(found.Add((first, second)));
                }
            }
        }

        var plants = grid.Squares.SelectMany(square => square.Plants).ToList();
        var near = 0;
        for (var i = 0; i < plants.Count; i++)
        {
            for (var j = 0; j < i; j++)
            {
                var (first, second) = (plants[i], plants[j]);
                Assert.IsFalse(found.Contains((first, second)) && found.Contains((second, first)), "Only once");
                if (Torus.Offset(first.Position, second.Position).Length() >= reach) continue;

                near++;
                Assert.IsTrue(found.Contains((first, second)) || found.Contains((second, first)), $"{first.Position} and {second.Position}");
            }
        }

        Assert.IsGreaterThan(20, near);
    }

    [TestMethod]
    public void NothingIsLeftOverlapping()
    {
        var session = SabpolesSession.Create(2, "lively", new Dictionary<string, float> { ["founderBatch"] = 24, ["founderBatchInterval"] = 2, ["thicketArea"] = 1, ["energyMultiplier"] = 20 });
        session.Init();
        var space = session.CurrentSpace;
        var bumps = 0;
        space.Collided += (_, _) => bumps++;

        var (overlapping, lookedAt) = (0, 0);
        for (var tick = 1; tick <= 15_000; tick++)
        {
            session.Tick(tick * 4);
            if (tick % 100 != 0) continue;

            // Any two that were missed would go on overlapping. Newborns can start out on top of somebody, and a crowd can push each other back together.
            var sabpoles = space.Sabpoles.ToList();
            lookedAt += sabpoles.Count;
            for (var i = 0; i < sabpoles.Count; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    if (Torus.Offset(sabpoles[i].Position, sabpoles[j].Position).Length() < sabpoles[i].Radius + sabpoles[j].Radius - 0.1f) overlapping++;
                }
            }
        }

        // Or this wouldn't be testing much.
        Assert.IsGreaterThan(300, bumps);
        Assert.IsLessThan(lookedAt / 100f, overlapping);

        var plants = space.Grid.Squares.SelectMany(square => square.Plants).ToList();
        Assert.IsGreaterThan(30, plants.Count);
        for (var i = 0; i < plants.Count; i++)
        {
            for (var j = 0; j < i; j++) Assert.IsGreaterThan(-0.1f, Torus.Offset(plants[i].Position, plants[j].Position).Length() - plants[i].Radius - plants[j].Radius);
        }
    }
    [TestMethod]
    public void SabpolesAreAlwaysInTheRightSquareInOrder()
    {
        // Mothers who don't wait for food, so that giving birth kills some of them.
        var session = SabpolesSession.Create(1, "lively", new Dictionary<string, float>
        {
            ["founderBatch"] = 24,
            ["founderBatchInterval"] = 5,
            ["thicketArea"] = 1,
            ["energyMultiplier"] = 20,
            ["pregnancyPatienceFraction"] = 0,
        });
        session.Init();
        var space = session.CurrentSpace;

        var moves = 0;
        Dictionary<Sabpole, GridSquare> before = [];
        for (var tick = 1; tick <= 10_000; tick++)
        {
            session.Tick(tick * 4);
            if (tick % 50 != 0) continue;

            Dictionary<Sabpole, GridSquare> now = [];
            foreach (var square in space.Grid.Squares)
            {
                var here = square.Things.Cast<Sabpole>().ToList();
                foreach (var sabpole in here)
                {
                    Assert.AreSame(square, space.Grid.At(sabpole.Position));
                    now.Add(sabpole, square);
                }

                CollectionAssert.AreEqual(here.OrderBy(sabpole => sabpole.Serial).ToList(), here);
            }

            CollectionAssert.AreEquivalent(space.Sabpoles.ToList(), now.Keys);
            moves += now.Count(pair => before.TryGetValue(pair.Key, out var was) && was != pair.Value);
            before = now;
        }

        // Or this wouldn't be testing much.
        Assert.IsGreaterThan(100, moves);
        Assert.IsGreaterThan(0, space.Deaths);
        Assert.IsGreaterThan(0, space.Births);
    }

    [TestMethod]
    public void OffsetsAreExactlyWhatTheRemainderSays()
    {
        Random random = new(1);
        float[] edges = [0, 300, 450, 600, 899.9999f, 900, 1350, -450, -1350, 5000];

        foreach (var x in edges.Concat(Enumerable.Range(0, 100_000).Select(_ => (random.NextSingle() * 3600) - 1800)))
        {
            var offset = Torus.Offset(Vector2.Zero, new(x, x));
            Assert.AreEqual(float.Ieee754Remainder(x, Torus.Size.X), offset.X);
            Assert.AreEqual(float.Ieee754Remainder(x, Torus.Size.Y), offset.Y);
        }
    }
}
