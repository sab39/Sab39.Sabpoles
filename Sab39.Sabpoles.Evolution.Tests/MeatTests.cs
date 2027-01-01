using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class MeatTests
{
    private const float Step = 0.1f;

    private static readonly Vector2 here = new(105, 105);

    private readonly World world = CreateWorld();

    private static World CreateWorld()
    {
        var world = Settings.CreateWorld();
        (world.Rules.CurrentSpeed, world.Rules.CurrentVariation, world.Rules.EddySpeed) = (0, 0, 0);
        world.Rules.PresenceNourishmentPerArea = 0;
        return world;
    }

    private MeatSettings rules => this.world.Get<MeatSettings>();

    /// <summary>
    /// A full-grown sabpole that's always willing to eat.
    /// </summary>
    /// <param name="stomach">How big its stomach is, or null for none.</param>
    /// <param name="energy">How much energy it has.</param>
    /// <param name="plantEating">How good it is at eating plants.</param>
    private Sabpole Create(float? stomach, float energy = 1, float plantEating = 2)
    {
        var phenotype = new Phenotype(new(new([]), new Dictionary<Genes.GeneId, Genes.Gene> { [new(SabpoleBody.UniqueId, nameof(SabpoleBody.PlantEatingEfficiency))] = new(plantEating) }), this.world)
            .Connect("will", ("on", EatEffector.UniqueId, 100));
        if (stomach is { } size)
        {
            phenotype = phenotype.With(new TestMutation("stomach", (body, builder) =>
            {
                var organ = builder.AddOrgan<StomachOrgan>(
                    StomachOrgan.UniqueId,
                    body,
                    (nameof(StomachOrgan.Size), new(size)),
                    (nameof(StomachOrgan.MeatEatingEfficiency), new(1)),
                    (nameof(StomachOrgan.DigestionSpeed), new(1)));
                builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, organ);
            }));
        }

        return new(this.world, phenotype, 1, energy) { Position = here };
    }

    private Corpse AddCorpse(float richness = 5, float radius = 1)
    {
        Corpse corpse = new(this.world, here, radius, richness);
        this.world.Grid.AddCorpse(corpse);
        return corpse;
    }

    private static void LiveFor(Sabpole sabpole, float seconds)
    {
        for (var i = 0; i < seconds / Step; i++) sabpole.Live(Step);
    }

    [TestMethod]
    public void OnlyThoseWithStomachsEatMeat()
    {
        var corpse = AddCorpse();
        var without = Create(stomach: null);
        LiveFor(without, 1);
        Assert.AreEqual(1, corpse.Radius);
        Assert.AreEqual(0, without.Body.FoodOverlap);

        var with = Create(stomach: 1);
        LiveFor(with, 1);
        Assert.IsLessThan(1, corpse.Radius);
        Assert.IsGreaterThan(0, with.Body.FoodOverlap);
        Assert.IsGreaterThan(0.9f, with.Body.EatingSpeed);
    }

    [TestMethod]
    public void MeatFillsTheStomachAndTurnsIntoEnergyLater()
    {
        this.rules.DigestionPerArea = 0;
        var corpse = AddCorpse();
        var sabpole = Create(stomach: 1);
        LiveFor(sabpole, 1);

        var stomach = sabpole.Body.Stomach!;
        Assert.AreEqual(0, sabpole.Eaten);
        Assert.AreEqual((Circle.Area(1) - corpse.Area) * corpse.Richness, stomach.Contents, 0.01f);

        this.world.Grid.RemoveCorpse(corpse);
        this.rules.DigestionPerArea = 0.1f;
        var before = stomach.Contents;
        LiveFor(sabpole, 5);

        Assert.AreEqual(before - (0.1f * sabpole.Area * 5), stomach.Contents, 0.05f);
        Assert.AreEqual((before - stomach.Contents) * this.world.EnergyMultiplier * stomach.GetDigestionEfficiency(sabpole), sabpole.Eaten, 0.01f);
        Assert.AreEqual(sabpole.Eaten, sabpole.EatenAsMeat);
    }

    [TestMethod]
    public void NeverHoldsMoreThanItsStomachCan()
    {
        this.rules.DigestionPerArea = 0;
        AddCorpse(richness: 100, radius: 3);
        var sabpole = Create(stomach: 0.5f);
        LiveFor(sabpole, 10);

        Assert.AreEqual(sabpole.Body.Stomach!.GetCapacity(sabpole), sabpole.Body.Stomach.Contents, 0.01f);
        Assert.AreEqual(0, sabpole.Body.EatingSpeed, 0.001f);
    }

    [TestMethod]
    public void DigestsNoMoreThanThereIsRoomFor()
    {
        AddCorpse();
        var sabpole = Create(stomach: 1, energy: 1);
        LiveFor(sabpole, 2);
        this.world.Grid.RemoveCorpse(this.world.Grid.At(here).Corpses[0]);

        // Full, as far as it notices.
        sabpole.Gain(1000);
        var before = sabpole.Body.Stomach!.Contents;
        LiveFor(sabpole, 5);
        Assert.IsGreaterThan(before * 0.95f, sabpole.Body.Stomach.Contents);
    }

    [TestMethod]
    public void StomachsTakeUpRoomForEnergyButNotForPregnancy()
    {
        var (without, with) = (Create(stomach: null), Create(stomach: 1));
        Assert.AreEqual(without.Capacity * (1 - this.rules.StomachStorageShare), with.Capacity, 0.001f);

        var child = Founders.Create(this.world, new(1));
        foreach (var each in new[] { without, with }) each.Body.Conceive(child, 0.1f);
        without.Body.Pregnancy!.Restore(1, 1);
        with.Body.Pregnancy!.Restore(1, 1);
        Assert.AreEqual(without.Capacity - without.UsualCapacity, with.Capacity - with.UsualCapacity, 0.001f);
    }

    [TestMethod]
    public void BeingGoodAtPlantsMakesDigestionWorse()
    {
        float efficiency(float plantEating)
        {
            var sabpole = Create(stomach: 1, plantEating: plantEating);
            return sabpole.Body.Stomach!.GetDigestionEfficiency(sabpole);
        }

        Assert.AreEqual(0.5f, efficiency(this.rules.DigestionHalvingPlantEating), 0.001f);
        Assert.IsGreaterThan(efficiency(3), efficiency(1));
    }

    [TestMethod]
    public void StomachsGetInTheWayOfEatingPlants()
    {
        float eaten(float? stomach)
        {
            Plant plant = new(this.world, here, 3);
            this.world.Grid.AddPlant(plant);
            var sabpole = Create(stomach, energy: 0.1f);
            sabpole.Live(Step);
            this.world.Grid.RemovePlant(plant);

            return Circle.Area(3) - plant.Area;
        }

        var without = eaten(null);
        Assert.AreEqual(without / 2, eaten(this.rules.PlantEatingHalvingStomach), without * 0.01f);
        Assert.AreEqual(without / 4, eaten(this.rules.PlantEatingHalvingStomach * 2), without * 0.01f);
    }

    [TestMethod]
    public void FullStomachsAreHeavy()
    {
        AddCorpse();
        var sabpole = Create(stomach: 1);
        var before = sabpole.Density;
        LiveFor(sabpole, 3);

        Assert.AreEqual(before + (this.rules.FullStomachMass * sabpole.Body.Stomach!.GetFullness(sabpole)), sabpole.Density, 0.05f);
        Assert.IsGreaterThan(before, sabpole.Density);
    }

    [TestMethod]
    public void CorpsesAreWorthMoreTheMoreEnergyThereWasButNotWhatWasEaten()
    {
        var empty = Create(stomach: null, energy: 0).LeaveCorpse();
        var full = Create(stomach: null, energy: 3).LeaveCorpse();
        Assert.AreEqual(this.rules.CorpseSustenance * Create(stomach: null).UsualCapacity, empty.Sustenance, 0.01f);
        Assert.AreEqual(empty.Sustenance + (3 * this.rules.CorpseEnergySustenance), full.Sustenance, 0.01f);

        this.rules.DigestionPerArea = 0;
        AddCorpse();
        var carnivore = Create(stomach: 1);
        LiveFor(carnivore, 2);
        Assert.IsGreaterThan(1, carnivore.Body.Stomach!.Contents);
        Assert.AreEqual((this.rules.CorpseSustenance * carnivore.UsualCapacity) + (carnivore.Energy * this.rules.CorpseEnergySustenance), carnivore.LeaveCorpse().Sustenance, 0.01f);
        Assert.IsLessThan(empty.Sustenance, Create(stomach: 1, energy: 0).LeaveCorpse().Sustenance);
    }

    [TestMethod]
    public void CorpsesDecayIntoNourishmentAndEatingThemLeavesLess()
    {
        var grid = this.world.Grid;
        var area = Circle.Area(1);
        var corpse = AddCorpse();
        for (var i = 0; i < 5 * this.world.Rules.CorpseDecayTime / 2; i++) grid.StepCorpses(this.world.Currents, 0.2f);
        Assert.AreEqual(area / 2, corpse.Area, 0.01f);
        Assert.AreEqual(this.world.Rules.DeathNourishmentPerArea * area / 2, grid.At(here).Nourishment, 0.05f);

        for (var i = 0; i < 5 * this.world.Rules.CorpseDecayTime / 2; i++) grid.StepCorpses(this.world.Currents, 0.2f);
        Assert.AreEqual(0, grid.CorpseCount);
        Assert.IsEmpty(grid.At(here).Corpses);

        grid.Deplete(here, 1000);
        grid.StepNourishment(this.world.Rules.DeathNourishmentCapTime * 10);
        AddCorpse(richness: 0.1f);
        LiveFor(Create(stomach: 1), 10);
        Assert.AreEqual(0, grid.CorpseCount);
        Assert.AreEqual(this.world.Rules.DeathNourishmentPerArea * area * this.rules.EatenMeatNourishment, grid.At(here).Nourishment, 0.1f);
    }

    [TestMethod]
    public void CorpsesHardlyDrift()
    {
        this.world.Rules.CurrentSpeed = 2;
        this.world.Currents.Update(0);
        var corpse = AddCorpse();
        var water = this.world.Currents.Drift(here, 0.001f).Length();
        for (var i = 0; i < 50; i++) this.world.Grid.StepCorpses(this.world.Currents, 0.2f);

        var moved = Torus.Offset(here, corpse.Position).Length();
        Assert.IsGreaterThan(0, moved);
        Assert.IsLessThan(water * 10 * 0.05f, moved);
    }

    [TestMethod]
    public void MeatSmellsOfHowMuchThereIsAndWhereItIs()
    {
        var founder = new Phenotype(new(new([])), this.world).With(new TestMutation("scent", (body, builder) => builder.AddOrgan<MeatScentOrgan>(MeatScentOrgan.UniqueId, body)));
        Sabpole sabpole = new(this.world, founder, 1, 1) { Position = here - new Vector2(8, 0) };
        var scent = sabpole.Body.GetOrgan<MeatScentOrgan>()!;

        scent.Smell(sabpole);
        Assert.AreEqual(0, scent.Strength);

        var settings = this.world.Get<ScentSettings>();
        AddCorpse(richness: settings.HalfMeatScent / Circle.Area(1));
        scent.Smell(sabpole);
        Assert.AreEqual(0.5f - (8 / settings.MeatScentReach), scent.Strength, 0.001f);
        Assert.AreEqual(0, sabpole.GetBearing(scent.Source), 0.001f);
    }

    [TestMethod]
    public void StomachsCanBeGainedOnceAndLost()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random);
        var gained = founder.Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random);
        Assert.IsNotNull(gained.Body.Stomach);
        Assert.HasCount(1, gained.Body.Stomach.Children);

        var type = (MutationType<GainStomachMutation>)MutationType<GainStomachMutation>.Instance;
        Assert.IsNull(type.Create(new(type, TestWorld.Default, gained, gained.Body, random)));

        var lost = gained.Mutate<LoseStomachMutation>(StomachOrgan.UniqueId, random);
        Assert.IsNull(lost.Body.Stomach);
        Assert.HasCount(founder.Body.GetOrgans<ConnectionOrgan>().Count(), lost.Body.GetOrgans<ConnectionOrgan>().ToList());
    }
}