using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class FounderTests
{
    private readonly Random random = new(1);

    [TestMethod]
    public void HowDifferentFoundersCanBeAndStillBreedIsASetting()
    {
        var world = Settings.CreateWorld();
        world.Get<Reproduction.ReproductionSettings>().FoundersHalfFertileDistance = 0.2f;

        Assert.AreEqual(0.2f, Founders.Create(world, new Random(1)).Body.HalfFertileDistance.Value);
    }

    [TestMethod]
    public void FoundersShareTheirMutationButNotTheirGenes()
    {
        var (first, second) = (Founders.Create(TestWorld.Default, this.random), Founders.Create(TestWorld.Default, this.random));

        CollectionAssert.AreEqual(first.Mutations.Mutations, second.Mutations.Mutations);
        Assert.AreNotEqual(first.Body.AdultRadius, second.Body.AdultRadius);
    }

    [TestMethod]
    public void FoundersMotherMoreReadilyTheMoreEnergyTheyHave()
    {
        var founder = Founders.Create(TestWorld.Default, this.random);

        // Half the time when it's half full, once it's a chance from 0 to 1, and being on a plant makes no difference.
        Assert.AreEqual(0.5f, (founder.GetOutput("mother", ("energy", 0)) + 1) / 2, 0.01f);
        Assert.AreEqual(0.5f, (founder.GetOutput("mother", ("energy", 0), ("food", 1)) + 1) / 2, 0.01f);
        Assert.IsGreaterThan(0.95f, (founder.GetOutput("mother", ("energy", 1)) + 1) / 2);
        Assert.IsLessThan(0.05f, (founder.GetOutput("mother", ("energy", -1)) + 1) / 2);
        Assert.IsGreaterThan(0.99f, founder.GetOutput("father"));
        Assert.IsGreaterThan(0.99f, founder.GetOutput("eat"));
    }

    [TestMethod]
    public void FinsAndTailDoNothingUntilSomethingIsLearned()
    {
        var founder = Founders.Create(TestWorld.Default, this.random);
        Assert.IsNull(founder.Body.GetOrgan<ThrustEffector>());

        var finned = founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        Assert.AreEqual(0, finned.GetOutput("thrust", ("food", -1), ("energy", 1)));

        var tailed = finned.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
        Assert.AreEqual(0, tailed.GetOutput("turn", ("food", -1), ("energy", 1)));
        Assert.IsEmpty(tailed.Body.GetOrgans<NeuronBase>());
        Assert.ContainsSingle(tailed.Body.GetOrgans<ThrustEffector>());
    }

    [TestMethod]
    public void ThrustStaysAsLongAsThereIsSomethingToUseIt()
    {
        var both = Founders.Create(TestWorld.Default, this.random).Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random).Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);

        var tailed = both.Mutate<LoseFinsMutation>(FinsOrgan.UniqueId, this.random);
        Assert.IsNotEmpty(tailed.Body.GetOrgans<ConnectionOrgan>().Where(connection => connection.Target == ThrustEffector.UniqueId));

        var neither = tailed.Mutate<LoseTailMutation>(TailOrgan.UniqueId, this.random);
        Assert.IsNull(neither.Body.GetOrgan<ThrustEffector>());
        Assert.IsNull(neither.Body.GetOrgan<TurnEffector>());

        var regained = neither.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
        Assert.IsNotNull(regained.Body.GetOrgan<ThrustEffector>());
        Assert.IsNotNull(regained.Body.GetOrgan<TurnEffector>());
    }

    [TestMethod]
    public void LowMutabilityMakesMutationsLessLikely()
    {
        Phenotype sabpole = new(new(new([]), new Dictionary<Genes.GeneId, Genes.Gene> { [new(SabpoleBody.UniqueId, nameof(SabpoleBody.Mutability))] = new(0.5f) }), TestWorld.Default);
        var type = (Mutations.MutationType<GainFinsMutation>)Mutations.MutationType<GainFinsMutation>.Instance;

        Assert.AreEqual(0.02f, type.GetLikelihood(new(type, TestWorld.Default, sabpole, sabpole.Body, this.random)), 0.0001f);
    }
}
