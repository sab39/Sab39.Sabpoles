using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class SettingsTests
{
    private readonly Random random = new(1);

    [TestMethod]
    public void EverySettingSaysWhatItDoesAndIsValidToStartWith()
    {
        Assert.HasCount(Settings.All.Length, Settings.All.Select(rule => rule.FileName).Distinct());

        foreach (var rule in Settings.All)
        {
            Assert.IsNotEmpty(rule.Summary, rule.Name);
            Assert.IsTrue(rule.IsValid(rule[TestWorld.Default]), rule.Name);
        }
    }

    [TestMethod]
    public void WorldsHaveTheirOwn()
    {
        var world = Settings.CreateWorld(KeyValuePair.Create("newEyeRange", 12f));

        Assert.AreEqual(12, world.Get<VisionSettings>().NewEyeRange);
        Assert.AreEqual(new VisionSettings().NewEyeRange, TestWorld.Default.Get<VisionSettings>().NewEyeRange);
        Assert.ThrowsExactly<InvalidDataException>(() => Settings.CreateWorld(KeyValuePair.Create("noSuchThing", 1f)));
    }

    [TestMethod]
    public void EveryTypeOfMutationHasAChance()
    {
        foreach (var type in MutationTypes.All) Assert.AreEqual(type.Likelihood, Settings.Named($"{char.ToLowerInvariant(type.Identifier[0])}{type.Identifier[1..]}Chance")![TestWorld.Default]);

        var world = Settings.CreateWorld(KeyValuePair.Create("gainFinsChance", 1f));
        var founder = Founders.Create(world, this.random);
        Phenotype[] children = [.. Enumerable.Range(0, 20).Select(_ => Phenotype.ChildOf(founder, founder, world, [MutationType<GainFinsMutation>.Instance], this.random))];

        // Nearly all of them, since how mutable each child is comes into it too.
        Assert.IsGreaterThan(14, children.Count(child => child.Body.GetOrgan<FinsOrgan>() is not null));
    }

    [TestMethod]
    public void NewThingsGoByTheSettings()
    {
        var world = Settings.CreateWorld(
            KeyValuePair.Create("newEyeRange", 12f),
            KeyValuePair.Create("newDimorphism", 0.25f),
            KeyValuePair.Create("newSensorRodsChance", 1f),
            KeyValuePair.Create("newSensorStrength", 1.5f),
            KeyValuePair.Create("blankPlasticity", 0.4f),
            KeyValuePair.Create("blankConnections", 1f));
        var founder = Founders.Create(world, this.random);

        var type = (MutationType<GainEyeMutation>)MutationType<GainEyeMutation>.Instance;
        founder.Add(type.Create(new(type, world, founder, founder.Body, this.random))!);

        var eye = founder.Body.GetOrgan<EyeOrgan>()!;
        Assert.AreEqual(new Genes.Gene(12, 0.25f), eye.Range);
        Assert.AreEqual(1.5f, eye.GetOrgan<RodsOrgan>()!.Strength.Value);
        Assert.AreEqual(0.4f, founder.Body.GetOrgans<ConnectionOrgan>().Single(connection => connection.Source == RodsOrgan.GetId(eye.Id)).Plasticity.Value);
    }

    [TestMethod]
    public void NewConesGoByWhatColourPlantsAndMeatAre()
    {
        var world = Settings.CreateWorld(KeyValuePair.Create("plantHue", 200f), KeyValuePair.Create("corpseHue", 300f), KeyValuePair.Create("newConeFocus", 1_000_000f));

        // Some are for plants, some for meat and some for its own kind.
        var hues = Enumerable.Range(0, 50).Select(_ => float.Round(NewCone.Pick(world, 20, this.random).Hue)).Distinct().Order().ToArray();
        CollectionAssert.AreEqual(new[] { 20f, 200f, 300f }, hues);
    }
}
