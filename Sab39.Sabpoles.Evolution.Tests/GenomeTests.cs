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

    private static Genome Create(Gene value, params TestMutation[] mutations)
        => new(new(mutations), new Dictionary<GeneId, Gene> { [declared] = value });

    [TestMethod]
    public void OrgansHaveTheirGenes()
    {
        var organ = Create(new(7, 0.1f), adding).CreateBody().GetOrgan<TestGeneOrgan>()!;

        Assert.AreEqual(new Gene(7, 0.1f), organ.Declared);
        Assert.AreEqual(new Gene(5), organ.Inherited);
        Assert.AreEqual(default, organ.NotAGene);
    }

    [TestMethod]
    public void BodyHasGenesWithoutAnyMutation()
    {
        var body = new Genome(new([])).CreateBody();

        Assert.AreEqual(SabpoleBody.StartingGenes[nameof(SabpoleBody.AdultRadius)], body.AdultRadius);
        Assert.HasCount(SabpoleBodyOrganType.Instance.Genes.Count, SabpoleBody.StartingGenes);
    }

    [TestMethod]
    public void OrganWithNothingToStartItsGenesIsAnError()
        => Assert.ThrowsExactly<ArgumentException>(() => new Genome(new([new TestMutation("a", (body, builder) => builder.AddOrgan<TestGeneOrgan>("organ", body))])));

    [TestMethod]
    public void AdditionCanOnlyStartGenesTheOrganHas()
        => Assert.ThrowsExactly<ArgumentException>(() => new Genome(new([new TestMutation("a", (body, builder) => builder.AddOrgan<TestOrgan>("organ", body, ("Missing", new(1))))])));

    [TestMethod]
    public void NewMutationLeavesExistingGenesAlone()
    {
        var genome = Create(new(7), adding).With(TestMutation.AddingGenes("other", "other", SabpoleBody.UniqueId, 3));

        Assert.AreEqual(7, genome.Genes[declared].Value);
        Assert.AreEqual(3, genome.Genes[declared with { Organ = "other" }].Value);
    }

    [TestMethod]
    public void OrganThatIsLostAndGainedAgainStartsFromScratch()
    {
        var lost = Create(new(7), adding).With(removing);
        Assert.IsFalse(lost.Genes.ContainsKey(declared));

        var regained = lost.With(TestMutation.AddingGenes("again", "organ", SabpoleBody.UniqueId, 3, 2));
        Assert.AreEqual(3, regained.Genes[declared].Value);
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
        Assert.AreEqual(7, Inherit(Create(new(7), adding), new(new([])))[declared].Value, 0.001f);
        Assert.AreEqual(7, Inherit(new(new([])), Create(new(7), adding))[declared].Value, 0.001f);
    }

    [TestMethod]
    public void OrgansCanChangeWhatTheyPassOn()
        => Assert.AreEqual(-5, Inherit(Create(new(7), adding), Create(new(7), adding))[negated].Value, 0.001f);

    [TestMethod]
    public void GenesDrift()
    {
        Sabpole parent = new(Create(new(7), adding));

        Assert.AreNotEqual(7, Genome.Inherit(parent, parent, new Random(1)).Genes[declared].Value);
    }

    [TestMethod]
    public void DormantOrgansKeepTheirGenesWithoutDriftingUntilTheyWakeUp()
    {
        var outer = TestMutation.Adding("outer", "outer");
        var inner = TestMutation.AddingGenes("inner", "organ", "outer", 5);
        Sabpole mother = new(Create(new(7), outer, inner));
        Sabpole father = new(new(new([inner])));

        var child = Enumerable.Range(0, 100).Select(seed => Genome.Inherit(mother, father, new Random(seed))).First(child => child.Mutations.Mutations.Length == 1);
        Assert.IsFalse(child.Genes.ContainsKey(declared));

        Sabpole dormant = new(child);
        var grandchild = Genome.Inherit(dormant, dormant, new Random(1));
        Assert.IsFalse(grandchild.Genes.ContainsKey(declared));

        Assert.AreEqual(7, grandchild.With(TestMutation.Adding("again", "outer")).Genes[declared].Value);
    }

    [TestMethod]
    public void GenesOfARemovedOrganAreNotKept()
    {
        Sabpole parent = new(Create(new(7), adding).With(removing));

        Assert.IsEmpty(parent.Genome.DormantGenes);
        Assert.IsEmpty(Genome.Inherit(parent, new(Create(new(7), adding)), new FixedRandom(InheritsAll)).DormantGenes);
    }

    [TestMethod]
    public void MutabilityScalesDrift()
    {
        Assert.AreEqual(getDrift(1) / 2, getDrift(0.5f), 0.001f);

        static float getDrift(float mutability)
        {
            Dictionary<GeneId, Gene> genes = new() { [declared] = new(7), [new(SabpoleBody.UniqueId, nameof(SabpoleBody.Mutability))] = new(mutability) };
            Sabpole parent = new(new(new([adding]), genes));

            return Genome.Inherit(parent, parent, new Random(1)).Genes[declared].Value - 7;
        }
    }

    [TestMethod]
    public void OrganRemovedInTheParentStartsFromScratchInAChildWithoutTheRemoval()
    {
        Sabpole mother = new(Create(new(7), adding).With(removing));
        Sabpole father = new(new(new([])));

        // Whichever of the mother's mutations each child gets, by chance.
        var children = Enumerable.Range(0, 100).Select(seed => Genome.Inherit(mother, father, new Random(seed)));
        var child = children.First(child => child.Genes.ContainsKey(declared));

        Assert.AreEqual(5, child.Genes[declared].Value);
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

    private static IReadOnlyDictionary<GeneId, Gene> Inherit(Genome mother, Genome father)
        => Genome.Inherit(new(mother), new(father), new FixedRandom(InheritsAll)).Genes;
}
