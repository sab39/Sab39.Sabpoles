using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class ScentTests
{
    private const float Tolerance = 0.001f;

    private readonly World world = Settings.CreateWorld();

    private readonly Random random = new(1);

    private static readonly Vector2 here = new(100, 100);

    private ScentSettings rules => this.world.Get<ScentSettings>();

    /// <summary>
    /// Puts a sabpole in the world that's as willing or unwilling to mate as this says, in either role, and has every sense of smell.
    /// </summary>
    /// <param name="offset">Where it is from <see cref="here"/>.</param>
    /// <param name="will">What always goes to both effectors: 0 is average.</param>
    /// <param name="mutations">How many mutations it has that nobody else does.</param>
    private Sabpole Add(Vector2 offset, float will = 0, int mutations = 0)
    {
        var phenotype = new Phenotype(new(new([])), TestWorld.Default)
            .Connect("will", ("on", FatherEffector.UniqueId, will), ("on", MotherEffector.UniqueId, will))
            .With(new TestMutation("scents", (body, builder) =>
            {
                builder.AddOrgan<NourishmentScentOrgan>(NourishmentScentOrgan.UniqueId, body);
                builder.AddOrgan<FatherScentOrgan>(FatherScentOrgan.UniqueId, body);
                builder.AddOrgan<MotherScentOrgan>(MotherScentOrgan.UniqueId, body);
            }));
        for (var i = 0; i < mutations; i++) phenotype = phenotype.With(new TestMutation(MutationId.Create(this.random)));

        Sabpole sabpole = new(this.world, phenotype, 1, 1) { Position = here + offset };
        this.world.Grid.AddThing(sabpole);

        return sabpole;
    }

    private static TScent Smell<TScent>(Sabpole sabpole)
        where TScent : ScentOrganBase, IScentOrgan<TScent>
    {
        var scent = sabpole.Body.GetOrgan<TScent>()!;

        // As its brain would have it do at each step, since others might have moved.
        sabpole.NearbyMates.Forget();
        ((ScentOrganType<TScent>)scent.Type).Sense(sabpole, [scent]);

        return scent;
    }

    [TestMethod]
    public void PheromonesFadeEvenlyAndReachFurtherTheStrongerTheyAre()
    {
        float smell(float distance, float will)
        {
            // Just as willing as each other, so that they're a perfect match.
            var self = Add(Vector2.Zero, will);
            var other = Add(new(0, distance), will);
            var strength = Smell<FatherScentOrgan>(self).Strength;
            Assert.AreEqual(strength, Smell<MotherScentOrgan>(self).Strength, Tolerance);

            this.world.Grid.RemoveThing(self);
            this.world.Grid.RemoveThing(other);

            return strength;
        }

        var reach = this.rules.PheromoneReach;
        Assert.AreEqual(0.8f, smell(reach * 0.2f, 100), Tolerance);
        Assert.AreEqual(0.2f, smell(reach * 0.8f, 100), Tolerance);
        Assert.AreEqual(0, smell(reach * 1.01f, 100));

        // An unwilling one still smells a little, but only from nearby.
        var least = this.rules.LeastPheromone;
        Assert.AreEqual(least / 2, smell(reach * least / 2, -100), Tolerance);
        Assert.AreEqual(0, smell(reach * least * 1.01f, -100));
    }

    [TestMethod]
    public void MatesSmellGoodOnlyToThoseReadyForThemAndBetterForGettingStronger()
    {
        float feel(float will, float moved)
        {
            var self = Add(Vector2.Zero, will);
            Smell<FatherScentOrgan>(self);

            // It hasn't had long enough to think about being willing yet.
            for (var i = 0; i < 5; i++) self.Think(0.1f);
            var other = Add(new(0, this.rules.PheromoneReach / 2), will: 100);
            other.Think(0.1f);
            var scent = Smell<FatherScentOrgan>(self);
            for (var i = 0; i < 1000; i++) Smell<FatherScentOrgan>(self);
            var steady = scent.GetSatisfaction(self);

            other.Position += new Vector2(0, moved);
            Smell<FatherScentOrgan>(self);
            var after = scent.GetSatisfaction(self);
            var direct = scent.Strength * this.rules.ScentSatisfaction * self.Body.ReadinessToMother;
            foreach (var each in new[] { self, other }) this.world.Grid.RemoveThing(each);

            Assert.IsGreaterThanOrEqualTo(direct - Tolerance, after);
            return after - direct;
        }

        // Nothing to it for one that isn't willing, or that's getting further away, beyond how strong it is.
        Assert.IsGreaterThan(0.01f, feel(100, -5));
        Assert.AreEqual(0, feel(100, 5), Tolerance);
        Assert.AreEqual(0, feel(-100, -5), Tolerance);
    }

    [TestMethod]
    public void MeatOnlySmellsGoodToThoseThatCanEatIt()
    {
        float feel(bool hasStomach)
        {
            var phenotype = new Phenotype(new(new([])), this.world).With(new TestMutation("meat", (body, builder) =>
            {
                builder.AddOrgan<MeatScentOrgan>(MeatScentOrgan.UniqueId, body);
                if (hasStomach) builder.AddOrgan<StomachOrgan>(StomachOrgan.UniqueId, body, (nameof(StomachOrgan.Size), new(1)), (nameof(StomachOrgan.MeatEatingEfficiency), new(1)), (nameof(StomachOrgan.DigestionSpeed), new(1)));
            }));

            Sabpole sabpole = new(this.world, phenotype, 1, 1) { Position = here };
            return Smell<MeatScentOrgan>(sabpole).GetSatisfaction(sabpole);
        }

        this.world.Grid.AddCorpse(new(this.world, here + new Vector2(5, 0), 1, 2));
        Assert.IsGreaterThan(0.01f, feel(hasStomach: true));
        Assert.AreEqual(0, feel(hasStomach: false));
    }

    [TestMethod]
    public void TheBetterTheMatchTheStrongerTheSmell()
    {
        var self = Add(Vector2.Zero, will: 100);
        var other = Add(new(5, 0), will: 100, mutations: 29);

        var match = 1 - Mating.GetInfertility(this.world, self.Body, GeneticDistance.Between(self.Phenotype, other.Phenotype, this.world));
        Assert.IsInRange(0.4f, 0.85f, match);
        Assert.AreEqual(match - (5 / this.rules.PheromoneReach), Smell<MotherScentOrgan>(self).Strength, Tolerance);
    }

    [TestMethod]
    public void SmellsAddUpAndComeFromWhereTheyAreOnAverage()
    {
        var self = Add(Vector2.Zero);
        self.Rotation = float.Pi / 2;
        Assert.AreEqual(0, self.GetBearing(Smell<FatherScentOrgan>(self).Source));

        // Straight ahead is down.
        Add(new(0, 5), will: 100);
        var one = Smell<FatherScentOrgan>(self).Strength;
        Assert.AreEqual(0, self.GetBearing(self.Body.GetOrgan<FatherScentOrgan>()!.Source), Tolerance);

        // Clockwise of that is left.
        Add(new(-5, 0), will: 100);
        var both = Smell<FatherScentOrgan>(self);
        Assert.AreEqual(0.25f, self.GetBearing(both.Source), Tolerance);
        Assert.AreEqual(1 - ((1 - one) * (1 - one)), both.Strength, Tolerance);
    }

    [TestMethod]
    public void NourishmentSmellsAsStrongAsTheGroundIsFertile()
    {
        var self = Add(Vector2.Zero);
        Assert.AreEqual(0, Smell<NourishmentScentOrgan>(self).Strength);

        this.world.Grid.EnrichByDying(here + new Vector2(5, 0), 5);
        var scent = Smell<NourishmentScentOrgan>(self);
        Assert.AreEqual(this.world.Grid.FertilityAt(here), scent.Strength);
        Assert.IsGreaterThan(0, scent.Strength);
        Assert.IsGreaterThan(0, scent.Source.X);
    }

    [TestMethod]
    public void ScentsCanBeGainedOnceAndLost()
    {
        void check<TGain, TScent>()
            where TGain : class, IMutation<TGain>
            where TScent : ScentOrganBase, IScentOrgan<TScent>
        {
            var founder = Founders.Create(TestWorld.Default, this.random);
            Assert.IsNull(founder.Body.GetOrgan<TScent>());

            var gained = founder.Mutate<TGain>(SabpoleBody.UniqueId, this.random);
            Assert.HasCount(2, gained.Body.GetOrgan<TScent>()!.Children);

            var type = (MutationType<TGain>)MutationType<TGain>.Instance;
            Assert.IsNull(type.Create(new(type, TestWorld.Default, gained, gained.Body, this.random)));

            var lost = gained.Mutate<LoseScentMutation>(TScent.UniqueId, this.random);
            Assert.IsNull(lost.Body.GetOrgan<TScent>());
            Assert.HasCount(founder.Body.GetOrgans<ConnectionOrgan>().Count(), lost.Body.GetOrgans<ConnectionOrgan>().ToList());
        }

        check<GainNourishmentScentMutation, NourishmentScentOrgan>();
        check<GainFatherScentMutation, FatherScentOrgan>();
        check<GainMotherScentMutation, MotherScentOrgan>();
        check<GainMeatScentMutation, MeatScentOrgan>();
    }

    [TestMethod]
    public void GeneticDistanceIsKeptUntilTheSettingsChange()
    {
        var (first, second, third) = (Add(Vector2.Zero), Add(new(5, 0), mutations: 10), Add(new(0, 5), mutations: 20));
        var expected = GeneticDistance.Between(first.Phenotype, second.Phenotype, this.world);

        for (var i = 0; i < 2; i++)
        {
            Assert.AreEqual(expected, first.GetGeneticDistance(second));
            Assert.AreEqual(expected, second.GetGeneticDistance(first));
            Assert.AreEqual(GeneticDistance.Between(first.Phenotype, third.Phenotype, this.world), first.GetGeneticDistance(third));
        }

        this.world.Get<InheritanceSettings>().MutationDistance *= 2;
        var changed = GeneticDistance.Between(first.Phenotype, second.Phenotype, this.world);
        Assert.IsGreaterThan(expected, changed);
        Assert.AreEqual(changed, second.GetGeneticDistance(first));
        Assert.AreEqual(changed, first.GetGeneticDistance(second));
    }
}
