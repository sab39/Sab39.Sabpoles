using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class FounderTests
{
    private readonly Random random = new(1);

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
        Assert.AreEqual(0.5f, (founder.GetOutput("mother", ("energy", 0), ("plants", 1)) + 1) / 2, 0.01f);
        Assert.IsGreaterThan(0.95f, (founder.GetOutput("mother", ("energy", 1)) + 1) / 2);
        Assert.IsLessThan(0.05f, (founder.GetOutput("mother", ("energy", -1)) + 1) / 2);
        Assert.IsGreaterThan(0.99f, founder.GetOutput("father"));
        Assert.IsGreaterThan(0.99f, founder.GetOutput("eat"));
    }

    [TestMethod]
    public void FinsAndTailComeWiredUp()
    {
        var founder = Founders.Create(TestWorld.Default, this.random);
        Assert.IsNull(founder.Body.GetOrgan<ThrustEffector>());

        var finned = founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        Assert.IsGreaterThan(0, finned.GetOutput("thrust", ("plants", -1)));
        Assert.IsLessThan(0, finned.GetOutput("thrust", ("plants", 1)));

        // Towards nourishment when it's hungry, and away when it's full.
        var tailed = finned.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
        Assert.IsGreaterThan(0, tailed.GetOutput("turn", ("nourishment", 0.5f), ("energy", -0.8f)));
        Assert.IsLessThan(0, tailed.GetOutput("turn", ("nourishment", 0.5f), ("energy", 0.8f)));
        Assert.ContainsSingle(tailed.Body.GetOrgans<ThrustEffector>());
    }

    [TestMethod]
    public void ThrustStaysAsLongAsThereIsSomethingToUseIt()
    {
        var both = Founders.Create(TestWorld.Default, this.random).Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random).Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);

        var tailed = both.Mutate<LoseFinsMutation>(FinsOrgan.UniqueId, this.random);
        Assert.IsNotNull(tailed.GetConnection("plants", "thrust"));

        var neither = tailed.Mutate<LoseTailMutation>(TailOrgan.UniqueId, this.random);
        Assert.IsNull(neither.Body.GetOrgan<ThrustEffector>());
        Assert.IsNull(neither.Body.GetOrgan<TurnEffector>());
        Assert.IsTrue(neither.Body.GetOrgans<NeuronBase>().All(neuron => neuron.IsUseless));

        // Everything's back if it's gained again.
        var regained = neither.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
        Assert.IsFalse(Assert.ContainsSingle(regained.Body.GetOrgans<NeuronBase>()).IsUseless);
        Assert.IsNotNull(regained.GetConnection(GainTailMutation.SteeringNeuronId, "turn"));
    }

    [TestMethod]
    public void LowMutabilityMakesMutationsLessLikely()
    {
        Phenotype sabpole = new(new(new([]), new Dictionary<Genes.GeneId, Genes.Gene> { [new(SabpoleBody.UniqueId, nameof(SabpoleBody.Mutability))] = new(0.5f) }), TestWorld.Default);
        var type = (Mutations.MutationType<GainFinsMutation>)Mutations.MutationType<GainFinsMutation>.Instance;

        Assert.AreEqual(0.02f, type.GetLikelihood(new(type, TestWorld.Default, sabpole, sabpole.Body, this.random)), 0.0001f);
    }
}
