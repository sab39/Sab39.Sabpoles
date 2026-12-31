using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class VisionTests
{
    private const float Tolerance = 0.0001f;

    private readonly Random random = new(1);

    /// <summary>
    /// Has an eye with rods and a cone, both connected to <c>eat</c>.
    /// </summary>
    private readonly Phenotype seeing = new Phenotype(new(new([])), TestWorld.Default).With(new TestMutation("eye", (body, builder) =>
    {
        var eye = builder.AddOrgan<EyeOrgan>("eye", body, (nameof(EyeOrgan.Direction), new(30)), (nameof(EyeOrgan.FieldOfView), new(90)), (nameof(EyeOrgan.Range), new(40)));
        builder.Connect(RodsOrgan.AddTo(eye, builder).Id, "eat", 0.4f);
        builder.Connect(ConeOrgan.AddTo(eye, "cone", new(100, 0.25f), builder).Id, "eat", -0.9f);
        builder.Connect(EyeDirectionReceptor.AddTo(eye, builder).Id, "eat", 0.6f);
    }));

    private static readonly (OrganId, float)[] inputs = [("eye/rods", 0.7f), ("cone", 0.3f), ("eye/direction", 0.5f)];

    [TestMethod]
    public void NewEyeHasOneThingToSeeBy()
    {
        for (var i = 0; i < 100; i++)
        {
            var body = Founders.Create(TestWorld.Default, this.random).Mutate<GainEyeMutation>(SabpoleBody.UniqueId, this.random).Body;

            var eye = Assert.ContainsSingle(body.GetOrgans<EyeOrgan>());
            Assert.ContainsSingle(eye.GetOrgans<SensorBase>());
            Assert.ContainsSingle(eye.GetOrgans<EyeDirectionReceptor>());
            Assert.IsInRange(-180f, 180f, eye.Direction.Value);
        }
    }

    [TestMethod]
    public void EachEyeMakesAnotherHalfAsLikely()
    {
        var type = (MutationType<GainEyeMutation>)MutationType<GainEyeMutation>.Instance;

        Assert.AreEqual(0.01f, type.GetLikelihood(new(type, TestWorld.Default, this.seeing, this.seeing.Body, this.random)), Tolerance);
    }

    [TestMethod]
    public void EyeOnlyGainsRodsOnce()
    {
        var type = MutationType<GainRodsMutation>.Instance;
        Assert.IsNull(type.GetMutationFor(new(type, TestWorld.Default, this.seeing, this.seeing.Body.Find("eye")!, new FixedRandom(0))));

        var without = this.seeing.Mutate<LoseRodsMutation>("eye/rods", this.random);
        Assert.IsNull(without.Body.Find("eye/rods"));
        Assert.IsNotNull(without.Mutate<GainRodsMutation>("eye", this.random).Body.Find("eye/rods"));
    }

    [TestMethod]
    public void EyeCanGainAnotherCone()
        => Assert.AreEqual(2, this.seeing.Mutate<GainConeMutation>("eye", this.random).Body.GetOrgans<ConeOrgan>().Count());

    [TestMethod]
    public void EyeGoesWithTheLastThingInIt()
    {
        var one = this.seeing.Mutate<LoseRodsMutation>("eye/rods", this.random);
        Assert.IsNotNull(one.Body.GetOrgan<EyeOrgan>());

        var none = one.Mutate<LoseConeMutation>("cone", this.random);
        Assert.IsNull(none.Body.GetOrgan<EyeOrgan>());
        Assert.IsEmpty(none.Body.GetOrgans<ConnectionOrgan>());
    }

    [TestMethod]
    public void LosingAnEyeTakesItsConnections()
    {
        var body = this.seeing.Mutate<LoseEyeMutation>("eye", this.random).Body;

        Assert.IsEmpty(body.GetOrgans<SensorBase>());
        Assert.IsEmpty(body.GetOrgans<ConnectionOrgan>());
    }

    [TestMethod]
    public void SplittingMakesNoDifferenceToWhatIsSeen()
    {
        var expected = this.seeing.GetOutput("eat", inputs);

        var eyes = this.seeing.Mutate<SplitEyeMutation>("eye", this.random);
        Assert.AreEqual(2, eyes.Body.GetOrgans<EyeOrgan>().Count());
        Assert.AreEqual(4, eyes.Body.GetOrgans<SensorBase>().Count());
        Assert.IsTrue(eyes.Body.GetOrgans<EyeOrgan>().All(eye => eye.Direction.Value == 30));
        Assert.AreEqual(expected, eyes.GetOutput("eat", inputs), Tolerance);

        var cones = this.seeing.Mutate<SplitConeMutation>("cone", this.random);
        Assert.AreEqual(2, cones.Body.GetOrgans<ConeOrgan>().Count());
        Assert.AreEqual(expected, cones.GetOutput("eat", inputs), Tolerance);
    }

    [TestMethod]
    public void ConesFollowTheirSabpolesHueAsFarAsTheyAreRelativeToIt()
    {
        TestMutation shifting = new("shift") { HueShift = 20 };

        Assert.AreEqual(105, this.seeing.With(shifting).Body.GetOrgan<ConeOrgan>()!.Hue.Value, Tolerance);

        // The child has the same mutations as the mother except for the one with the shift, or not, by chance.
        var shifted = this.seeing.With(shifting);
        var child = Enumerable.Range(0, 100).Select(seed => Phenotype.ChildOf(shifted, this.seeing, TestWorld.Default, [], new SteadyRandom(seed))).First(child => child.Mutations.Mutations.Length == 1);

        Assert.AreEqual(100, child.Body.GetOrgan<ConeOrgan>()!.Hue.Value, Tolerance);
    }

    [TestMethod]
    [DataRow(5f)]
    [DataRow(60f)]
    [DataRow(180f)]
    [DataRow(270f)]
    [DataRow(359.9f)]
    [DataRow(360f)]
    public void EyesSeeEverythingInViewAndNothingElse(float fieldOfView)
    {
        var world = Settings.CreateWorld();
        for (var i = 0; i < 3000; i++) world.Grid.AddPlant(new(world, somewhere(), 0.3f + (this.random.NextSingle() * 3)));

        Sabpole create(Vector2 position, float direction, float range)
        {
            var phenotype = new Phenotype(new(new([])), TestWorld.Default).With(new TestMutation("eye", (body, builder) =>
            {
                var eye = builder.AddOrgan<EyeOrgan>("eye", body, (nameof(EyeOrgan.Direction), new(direction)), (nameof(EyeOrgan.FieldOfView), new(fieldOfView)), (nameof(EyeOrgan.Range), new(range)));
                RodsOrgan.AddTo(eye, builder);
            }));

            return new(world, phenotype, 1, 1) { Position = position, Rotation = this.random.NextSingle() * float.Tau };
        }

        // Near the edges and corners as well, where the world wraps.
        List<Sabpole> sabpoles = [.. Enumerable.Range(0, 400).Select(i => create(i % 4 == 0 ? Torus.Wrap(somewhere() / 20) : somewhere(), (this.random.NextSingle() * 360) - 180, 5 + (this.random.NextSingle() * 95)))];
        foreach (var sabpole in sabpoles) world.Grid.AddThing(sabpole);
        List<IThing> things = [.. world.Grid.Squares.SelectMany(square => square.Plants), .. sabpoles];

        var seeing = 0;
        foreach (var sabpole in sabpoles)
        {
            var eye = sabpole.Body.GetOrgan<EyeOrgan>()!;
            var rods = eye.GetOrgans<RodsOrgan>().Single();
            var expected = 0f;
            foreach (var thing in things)
            {
                var offset = Torus.Offset(sabpole.Position, thing.Position);
                var angle = float.RadiansToDegrees(float.Atan2(offset.Y, offset.X) - sabpole.Rotation);
                var centrality = 1 - (float.Abs(Hues.GetOffset(eye.Direction.Value, angle)) / (fieldOfView / 2));
                if (thing != sabpole && offset.Length() < eye.Range.Value && centrality > 0) expected += float.Min(1, thing.Radius / offset.Length()) * centrality * rods.Strength.Value;
            }

            ((EyeOrganType)eye.Type).Sense(sabpole, [eye]);
            Assert.AreEqual(expected, rods.Seen, 0.001f + (expected * 0.0001f), $"From {sabpole.Position}");
            if (expected > 0) seeing++;
        }

        Assert.IsGreaterThan(100, seeing);

        Vector2 somewhere() => new Vector2(this.random.NextSingle(), this.random.NextSingle()) * Torus.Size;
    }

    [TestMethod]
    public void EyesTellWhichWayWhatTheySeeIs()
    {
        var world = Settings.CreateWorld();
        Sabpole sabpole = new(world, this.seeing, 1, 1) { Position = new(100, 100), Rotation = 0.5f };
        var receptor = sabpole.Body.GetOrgan<EyeDirectionReceptor>()!;

        float look()
        {
            var eye = receptor.Parent;
            ((EyeOrganType)eye.Type).Sense(sabpole, [eye]);
            return receptor.Read(sabpole);
        }

        void addPlant(float degrees, float radius) => world.Grid.AddPlant(new(world, sabpole.Position + (20 * Sabpole.GetHeading(sabpole.Rotation + float.DegreesToRadians(degrees))), radius));

        Assert.AreEqual(0, look());

        // The eye looks 30 degrees to the right, but it's by the way the sabpole is facing.
        addPlant(45, 2);
        Assert.AreEqual(45f / 180, look(), 0.001f);

        // As near the middle of its view the other way, but smaller, so it's nearer the first.
        addPlant(15, 1);
        Assert.IsInRange(31f / 180, 44f / 180, look());
    }

    [TestMethod]
    public void BareTrunksLookLikeAMuchSmallerPlant()
    {
        var world = Settings.CreateWorld();
        Plant plant = new(world, new(110, 100), 2);
        world.Grid.AddPlant(plant);
        plant.Grow(0.2f, 100);
        Sabpole sabpole = new(world, this.seeing, 1, 1) { Position = new(100, 100) };
        var eye = sabpole.Body.GetOrgan<EyeOrgan>()!;

        List<float> look()
        {
            ((EyeOrganType)eye.Type).Sense(sabpole, [eye]);
            return [.. eye.Sensors.Select(sensor => sensor.Seen)];
        }

        var fresh = look();
        var expected = plant.TrunkRadius * world.Rules.TrunkApparentSize / plant.Radius;
        plant.Shrink(plant.Area);
        world.Grid.ClearAway(plant);
        Assert.IsTrue(plant.IsBare);
        var bare = look();

        Assert.HasCount(2, fresh);
        for (var i = 0; i < fresh.Count; i++)
        {
            Assert.IsGreaterThan(0, fresh[i]);
            Assert.AreEqual(fresh[i] * expected, bare[i], Tolerance);
        }
    }

    /// <summary>
    /// Rolls 0.25 or 0.75 at random, which makes anything normally distributed 0, give or take rounding.
    /// </summary>
    private sealed class SteadyRandom(int seed) : Random(seed)
    {
        public override float NextSingle() => Next(2) == 0 ? 0.25f : 0.75f;
    }
}
