using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class GenomeTests
{
    // Inherits everything, by picking the mother whenever there's a choice, with nothing random about any value.
    private const float InheritsAll = 0.25f;

    private static readonly GeneId declared = new("organ", nameof(TestGeneOrgan.Declared));
    private static readonly GeneId negated = new("organ", nameof(TestGeneOrgan.Negated));

    private static readonly TestMutation adding = TestMutation.AddingGenes("adding", "organ", SabpoleBody.UniqueId, 5);
    private static readonly TestMutation removing = TestMutation.Removing("removing", "organ", ["adding"], 1);

    private static readonly Phenotype plain = new(new(new([])), TestWorld.Default);

    private static Phenotype Create(Gene value, params TestMutation[] mutations)
        => new(new(new(mutations), new Dictionary<GeneId, Gene> { [declared] = value }), TestWorld.Default);

    /// <summary>
    /// A child without any new mutations.
    /// </summary>
    private static Phenotype GetChild(Phenotype mother, Phenotype father, Random random) => Phenotype.ChildOf(mother, father, TestWorld.Default, [], random);

    private static IReadOnlyDictionary<GeneId, Gene> Inherit(Phenotype mother, Phenotype father) => GetChild(mother, father, new FixedRandom(InheritsAll)).Genome.Genes;

    [TestMethod]
    public void OrgansHaveTheirGenes()
    {
        var organ = Create(new(7, 0.1f), adding).Body.GetOrgan<TestGeneOrgan>()!;

        Assert.AreEqual(new Gene(7, 0.1f), organ.Declared);
        Assert.AreEqual(new Gene(5), organ.Inherited);
        Assert.AreEqual(default, organ.NotAGene);
    }

    [TestMethod]
    public void BodyHasGenesWithoutAnyMutation()
    {
        Assert.AreEqual(SabpoleBody.StartingGenes[nameof(SabpoleBody.AdultRadius)], plain.Body.AdultRadius);
        Assert.HasCount(SabpoleBodyOrganType.Instance.Genes.Count, SabpoleBody.StartingGenes);
    }

    [TestMethod]
    public void OrganWithNothingToStartItsGenesIsAnError()
        => Assert.ThrowsExactly<ArgumentException>(() => plain.With(new TestMutation("a", (body, builder) => builder.AddOrgan<TestGeneOrgan>("organ", body))));

    [TestMethod]
    public void MutationCanOnlyStartGenesTheOrganHas()
        => Assert.ThrowsExactly<ArgumentException>(() => plain.With(new TestMutation("a", (body, builder) => builder.AddOrgan<TestOrgan>("organ", body, ("Missing", new(1))))));

    [TestMethod]
    public void NewMutationLeavesExistingGenesAlone()
    {
        var genes = Create(new(7), adding).With(TestMutation.AddingGenes("other", "other", SabpoleBody.UniqueId, 3)).Genome.Genes;

        Assert.AreEqual(7, genes[declared].Value);
        Assert.AreEqual(3, genes[declared with { Organ = "other" }].Value);
    }

    [TestMethod]
    public void OrganThatIsLostAndGainedAgainStartsFromScratch()
    {
        var lost = Create(new(7), adding).With(removing);
        Assert.IsFalse(lost.Genome.Genes.ContainsKey(declared));

        var regained = lost.With(TestMutation.AddingGenes("again", "organ", SabpoleBody.UniqueId, 3, 2));
        Assert.AreEqual(3, regained.Genome.Genes[declared].Value);
    }

    [TestMethod]
    public void GeneBothParentsHaveIsBlendedEvenFromDifferentMutations()
    {
        var other = TestMutation.AddingGenes("other", "organ", SabpoleBody.UniqueId, 5);

        Assert.AreEqual(4, Inherit(Create(new(2, 0), adding), Create(new(6, 0), adding))[declared].Value, 0.001f);
        Assert.AreEqual(4, Inherit(Create(new(2, 0), adding), Create(new(6, 0), other))[declared].Value, 0.001f);
    }

    [TestMethod]
    public void GeneOnlyOneParentHasIsAsThatParentHasIt()
    {
        Assert.AreEqual(7, Inherit(Create(new(7), adding), plain)[declared].Value, 0.001f);
        Assert.AreEqual(7, Inherit(plain, Create(new(7), adding))[declared].Value, 0.001f);
    }

    [TestMethod]
    public void OrgansCanChangeWhatTheyPassOn()
        => Assert.AreEqual(-5, Inherit(Create(new(7), adding), Create(new(7), adding))[negated].Value, 0.001f);

    [TestMethod]
    public void GenesDrift()
    {
        var parent = Create(new(7), adding);

        Assert.AreNotEqual(7, GetChild(parent, parent, new Random(1)).Genome.Genes[declared].Value);
    }

    [TestMethod]
    public void OrganAndGenomeAgreeAfterDrift()
    {
        var parent = Create(new(7), adding);
        var child = GetChild(parent, parent, new Random(1));

        Assert.AreEqual(child.Genome.Genes[declared], child.Body.GetOrgan<TestGeneOrgan>()!.Declared);
    }

    [TestMethod]
    public void DormantOrgansKeepTheirGenesWithoutDriftingUntilTheyWakeUp()
    {
        var outer = TestMutation.Adding("outer", "outer");
        var inner = TestMutation.AddingGenes("inner", "organ", "outer", 5);
        var mother = Create(new(7), outer, inner);
        Phenotype father = new(new(new([inner])), TestWorld.Default);

        var child = Enumerable.Range(0, 100).Select(seed => GetChild(mother, father, new Random(seed))).First(child => child.Mutations.Mutations.Length == 1);
        Assert.IsFalse(child.Genome.Genes.ContainsKey(declared));

        var grandchild = GetChild(child, child, new Random(1));
        Assert.IsFalse(grandchild.Genome.Genes.ContainsKey(declared));

        Assert.AreEqual(7, grandchild.With(TestMutation.Adding("again", "outer", 1)).Genome.Genes[declared].Value);
    }

    [TestMethod]
    public void GenesOfARemovedOrganAreNotKept()
    {
        var parent = Create(new(7), adding).With(removing);

        Assert.IsEmpty(parent.Genome.DormantGenes);
        Assert.IsEmpty(GetChild(parent, Create(new(7), adding), new FixedRandom(InheritsAll)).Genome.DormantGenes);
    }

    [TestMethod]
    public void MutabilityScalesDrift()
    {
        Assert.AreEqual(getDrift(1) / 2, getDrift(0.5f), 0.001f);

        static float getDrift(float mutability)
        {
            Dictionary<GeneId, Gene> genes = new() { [declared] = new(7), [new(SabpoleBody.UniqueId, nameof(SabpoleBody.Mutability))] = new(mutability) };
            Phenotype parent = new(new(new([adding]), genes), TestWorld.Default);

            return GetChild(parent, parent, new Random(1)).Genome.Genes[declared].Value - 7;
        }
    }

    [TestMethod]
    public void OrganRemovedInTheParentStartsFromScratchInAChildWithoutTheRemoval()
    {
        var mother = Create(new(7), adding).With(removing);

        // Whichever of the mother's mutations each child gets, by chance.
        var children = Enumerable.Range(0, 100).Select(seed => GetChild(mother, plain, new Random(seed)));
        var child = children.First(child => child.Genome.Genes.ContainsKey(declared));

        Assert.AreEqual(5, child.Genome.Genes[declared].Value);
    }

    private sealed class NoSetterOrgan(OrganContext context) : OrganBase<IOrgan>(context)
    {
        [Gene]
        public Gene Fixed { get; }
    }

    private sealed class WrongTypeOrgan(OrganContext context) : OrganBase<IOrgan>(context)
    {
        [Gene]
        public float Wrong { get; private init; }
    }

    [TestMethod]
    public void GenePropertiesHaveToBeSettableGenes()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => new GeneProperties<NoSetterOrgan>());
        Assert.ThrowsExactly<InvalidOperationException>(() => new GeneProperties<WrongTypeOrgan>());
    }
}
