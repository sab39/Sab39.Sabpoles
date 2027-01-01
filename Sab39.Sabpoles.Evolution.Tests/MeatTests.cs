using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Movement;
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
    /// <param name="energy">How much energy it has, which is enough for it not to fall asleep unless this says otherwise.</param>
    /// <param name="plantEating">How good it is at eating plants.</param>
    private Sabpole Create(float? stomach, float energy = 2, float plantEating = 2)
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

    private Corpse AddCorpse(float richness = 0.5f, float radius = 1)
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
    public void RicherCorpsesAreMoreColourful()
    {
        var half = this.world.Rules.HalfColourCorpseRichness;
        Assert.AreEqual(0.5f, AddCorpse(half).Saturation, 0.001f);

        // However rich they are already.
        Assert.IsGreaterThan(AddCorpse(half * 4).Saturation + 0.01f, AddCorpse(half * 6).Saturation);
        Assert.AreEqual(0, AddCorpse(0).Saturation);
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
        this.rules.DigestedEnergyPerArea = 0;
        var corpse = AddCorpse();
        var sabpole = Create(stomach: 1);
        LiveFor(sabpole, 1);

        var stomach = sabpole.Body.Stomach!;
        Assert.AreEqual(0, sabpole.Eaten);
        Assert.AreEqual((Circle.Area(1) - corpse.Area) * this.rules.MeatFilling * this.world.Rules.EnergyMultiplier, stomach.Contents, 0.01f);

        this.world.Grid.RemoveCorpse(corpse);
        this.rules.DigestedEnergyPerArea = 0.01f;
        var before = stomach.Contents;
        LiveFor(sabpole, 5);

        Assert.AreEqual(0.01f * sabpole.Area * 5, sabpole.Eaten, 0.002f);
        Assert.AreEqual((before - stomach.Contents) * corpse.Richness * this.rules.StomachEnergy * stomach.GetDigestionEfficiency(sabpole), sabpole.Eaten, 0.01f);
        Assert.AreEqual(sabpole.Eaten, sabpole.EatenAsMeat);
    }

    [TestMethod]
    public void PoorMeatIsJustAsFillingButDoesNotLastAsLong()
    {
        (float Contents, float Energy, float Left, float Eaten) eat(float richness)
        {
            var corpse = AddCorpse(richness);
            var sabpole = Create(stomach: 1);
            var digestion = this.rules.DigestedEnergyPerArea;
            this.rules.DigestedEnergyPerArea = 0;
            LiveFor(sabpole, 1);
            this.world.Grid.RemoveCorpse(corpse);

            var stomach = sabpole.Body.Stomach!;
            var (contents, energy) = (stomach.Contents, stomach.GetEnergy(sabpole));
            this.rules.DigestedEnergyPerArea = digestion;
            LiveFor(sabpole, 5);

            return (contents, energy, stomach.Contents, sabpole.Eaten);
        }

        var (poor, rich) = (eat(1), eat(4));
        Assert.AreEqual(poor.Contents, rich.Contents, 0.001f);
        Assert.AreEqual(4 * poor.Energy, rich.Energy, 0.01f);

        // The same energy, out of a quarter as much.
        Assert.IsGreaterThan(0, poor.Eaten);
        Assert.AreEqual(poor.Eaten, rich.Eaten, 0.001f);
        Assert.AreEqual(poor.Contents - poor.Left, 4 * (rich.Contents - rich.Left), 0.001f);
    }

    [TestMethod]
    public void WhatIsInTheStomachIsAsRichAsEverythingThatWentInOnAverage()
    {
        var sabpole = Create(stomach: 1);
        var stomach = sabpole.Body.Stomach!;
        stomach.Fill(0.5f, richness: 4);
        Assert.AreEqual(4, stomach.Richness);
        var energy = stomach.GetEnergy(sabpole);

        stomach.Fill(1.5f, richness: 0);
        Assert.AreEqual(1, stomach.Richness, 0.001f);
        Assert.AreEqual(energy, stomach.GetEnergy(sabpole), 0.001f);

        // Starting again once it's empty, and never stuck with what's worth nothing.
        stomach.Digest(sabpole, 1000);
        Assert.AreEqual(0, stomach.Contents);
        stomach.Fill(1, richness: 0);
        Assert.AreEqual(0, stomach.Richness);
        stomach.Digest(sabpole, 1);
        Assert.AreEqual(0, stomach.Contents);
    }

    /// <summary>
    /// However badly it digests, as long as there's some left.
    /// </summary>
    [TestMethod]
    [DataRow(1)]
    [DataRow(10)]
    public void RunsDownSlowerButStillRunsDownWithFoodInItsStomach(float plantEating)
    {
        AddCorpse(richness: 50, radius: 3);
        var (with, without) = (Create(stomach: 1, energy: 4, plantEating), Create(stomach: null, energy: 4, plantEating));
        LiveFor(with, 10);
        this.world.Grid.RemoveCorpse(this.world.Grid.At(here).Corpses[0]);

        // As much as they spend when they're evolved and getting on a bit.
        var (from, fromWithout) = (with.Energy, without.Energy);
        for (var i = 0; i < 60 / Step; i++)
        {
            foreach (var each in new[] { with, without })
            {
                each.Pay(EnergyUse.Upkeep, 0.006f * each.Area * Step);
                each.Live(Step);
            }
        }

        Assert.IsGreaterThan(0, with.Body.Stomach!.Contents);
        Assert.IsGreaterThan(0.1f, from - with.Energy);
        Assert.IsGreaterThan(1.5f * (from - with.Energy), fromWithout - without.Energy);
    }

    [TestMethod]
    public void NeverHoldsMoreThanItsStomachCan()
    {
        this.rules.DigestedEnergyPerArea = 0;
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
        var sabpole = Create(stomach: 1);
        LiveFor(sabpole, 2);
        this.world.Grid.RemoveCorpse(this.world.Grid.At(here).Corpses[0]);

        // Full, as far as it notices.
        sabpole.Gain(1000);
        var before = sabpole.Body.Stomach!.Contents;
        LiveFor(sabpole, 5);
        Assert.IsGreaterThan(before * 0.95f, sabpole.Body.Stomach.Contents);
    }

    [TestMethod]
    public void BreedingCountsWhatIsInTheStomachAsEnergy()
    {
        Sabpole create(float contents)
        {
            var sabpole = Create(stomach: 1, energy: 0.3f);
            sabpole.Body.Stomach!.Fill(contents, richness: 1);
            sabpole.Body.Conceive(Founders.Create(this.world, new(1)), 0);
            sabpole.Body.Pregnancy!.Restore(1, 0.1f);
            sabpole.Think(Step);

            return sabpole;
        }

        var (hungry, full) = (create(0), create(3));
        Assert.AreEqual(hungry.EnergyFraction, full.EnergyFraction, 0.001f);
        Assert.AreEqual(hungry.EnergyFraction, hungry.ReserveFraction);
        Assert.AreEqual(1, full.ReserveFraction);
        Assert.AreEqual(0, hungry.Body.Pregnancy!.GetReadiness(hungry));
        Assert.AreEqual(1, full.Body.Pregnancy!.GetReadiness(full));

        // It costs as much, but out of its stomach.
        var (energy, contents) = (full.Energy, full.Body.Stomach!.Contents);
        full.PayForChild(EnergyUse.Pregnancy, 0.1f);
        Assert.AreEqual(energy, full.Energy, 0.001f);
        Assert.IsLessThan(contents, full.Body.Stomach.Contents);
        Assert.AreEqual(0.2f, full.GiveUp(0.2f), 0.001f);
        Assert.AreEqual(energy, full.Energy, 0.001f);

        hungry.PayForChild(EnergyUse.Pregnancy, 0.1f);
        Assert.AreEqual(0.2f, hungry.Energy, 0.01f);

        // Never more than there is altogether.
        Assert.AreEqual(hungry.Energy, hungry.GiveUp(5), 0.001f);
        Assert.IsTrue(hungry.IsDead);
        var all = full.Reserves;
        Assert.AreEqual(all, full.GiveUp(100), 0.01f);
    }

    [TestMethod]
    public void StomachsLeaveAsMuchRoomForEnergyAsEver()
    {
        var (without, with) = (Create(stomach: null), Create(stomach: 1));
        Assert.AreEqual(without.Capacity, with.Capacity);

        var child = Founders.Create(this.world, new(1));
        foreach (var each in new[] { without, with }) each.Body.Conceive(child, 0.1f);
        without.Body.Pregnancy!.Restore(1, 1);
        with.Body.Pregnancy!.Restore(1, 1);
        Assert.AreEqual(without.Capacity - without.UsualCapacity, with.Capacity - with.UsualCapacity, 0.001f);
    }

    [TestMethod]
    public void SpendingAgesThemLessTheMoreThereIsInTheirStomachs()
    {
        float exertion(float? size, float contents)
        {
            var sabpole = Create(size);
            sabpole.Body.Stomach?.Fill(contents, richness: 1);
            sabpole.Pay(EnergyUse.Upkeep, 0.1f);

            return sabpole.Exertion;
        }

        var without = Create(stomach: null);
        Assert.AreEqual(0.1f / without.UsualCapacity, exertion(null, 0), 0.0001f);

        // An empty one makes no difference, however big it is.
        Assert.AreEqual(exertion(null, 0), exertion(1, 0));

        var eater = Create(1);
        var energy = this.rules.StomachEnergy * eater.Body.Stomach!.GetDigestionEfficiency(eater);
        Assert.AreEqual(0.1f / (eater.UsualCapacity + energy), exertion(1, 1), 0.0001f);
        Assert.IsLessThan(exertion(1, 0.5f), exertion(1, 1));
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
    public void BiggerStomachsDigestBetterUnlessSizeMakesNoDifference()
    {
        float efficiency(float stomach)
        {
            var sabpole = Create(stomach);
            return sabpole.Body.Stomach!.GetDigestionEfficiency(sabpole);
        }

        var best = float.Exp2(-2 / this.rules.DigestionHalvingPlantEating);
        // The smallest that works is still worth having.
        Assert.AreEqual(best / 2, efficiency(this.rules.HalfDigestingStomach), 0.001f);
        Assert.AreEqual(best / 2, efficiency(StomachOrgan.LeastWorking), 0.001f);
        Assert.IsGreaterThan(0.95f * best, efficiency(0.7f));

        this.rules.HalfDigestingStomach = 0;
        Assert.AreEqual(best, efficiency(StomachOrgan.LeastWorking), 0.001f);
    }

    [TestMethod]
    public void BalancingMakesNoDifferenceToMeat()
    {
        float fill()
        {
            var corpse = AddCorpse();
            var sabpole = Create(stomach: 1, energy: 0.1f);
            sabpole.Live(Step);
            this.world.Grid.RemoveCorpse(corpse);

            return sabpole.Body.Stomach!.Contents;
        }

        this.rules.DigestedEnergyPerArea = 0;
        var (meat, plants) = (fill(), this.world.PlantEnergyMultiplier);

        // Heading for far too many.
        for (var i = 0; i < 100; i++) this.world.Balancing.Update(this.world.Rules, 5000, 100, isFounding: false, seconds: 1);

        Assert.IsLessThan(plants / 2, this.world.PlantEnergyMultiplier);
        Assert.AreEqual(meat, fill(), 0.0001f);
    }

    /// <summary>
    /// Or those living on meat could live on each other.
    /// </summary>
    [TestMethod]
    public void CorpsesOfThoseWithStomachsGiveLessThanTheyWereBornWith()
    {
        for (var size = StomachOrgan.LeastWorking; size <= 1.5f; size += 0.01f)
        {
            // As full as it can be, and eaten by another just like it that's as good at digesting as any could be.
            var eater = Create(size, plantEating: 0.1f);
            var corpse = Create(size, energy: eater.UsualCapacity).LeaveCorpse();
            var energy = corpse.Meat * this.rules.MeatFilling * this.world.Rules.EnergyMultiplier * this.rules.StomachEnergy * eater.Body.Stomach!.GetDigestionEfficiency(eater);

            Assert.IsLessThan(eater.UsualCapacity, energy, $"{size}");
        }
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

        // However small.
        Assert.AreEqual(0, eaten(StomachOrgan.LeastWorking), 0.0001f);

        // Unless the settings say otherwise.
        this.rules.PlantEatingHalvingStomach = 0.5f;
        Assert.AreEqual(without / 2, eaten(this.rules.PlantEatingHalvingStomach), without * 0.01f);
        Assert.IsLessThan(without * 0.01f, eaten(this.rules.PlantEatingHalvingStomach * 2));
    }

    [TestMethod]
    public void TooSmallAStomachIsAsGoodAsNone()
    {
        AddCorpse();
        var (none, small) = (Create(stomach: null), Create(stomach: StomachOrgan.LeastWorking - 0.01f));
        foreach (var each in new[] { none, small }) LiveFor(each, 2);

        Assert.IsNull(small.Body.Stomach);
        Assert.AreEqual(1, this.world.Grid.At(here).Corpses[0].Radius);
        Assert.AreEqual(none.Capacity, small.Capacity);
        Assert.AreEqual(none.Density, small.Density);
        Assert.AreEqual(none.Energy, small.Energy);
        Assert.AreEqual(none.Body.PlantEatingSpeed, small.Body.PlantEatingSpeed);
        Assert.AreEqual(0, small.Body.FoodOverlap);
        Assert.IsNotNull(Create(stomach: StomachOrgan.LeastWorking).Body.Stomach);
    }


    [TestMethod]
    public void WhatADormantStomachIsConnectedToIsDormantTooButItCanGrowBack()
    {
        Phenotype create(float size) => new Phenotype(new(new([])), this.world)
            .With(new TestMutation("stomach", (body, builder) =>
            {
                var organ = builder.AddOrgan<StomachOrgan>(StomachOrgan.UniqueId, body, (nameof(StomachOrgan.Size), new(size)), (nameof(StomachOrgan.MeatEatingEfficiency), new(1)), (nameof(StomachOrgan.DigestionSpeed), new(1)));
                builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, organ);
            }))
            .Connect("wire", (StomachReceptor.UniqueId, EatEffector.UniqueId, 1));

        var (working, dormant) = (create(StomachOrgan.LeastWorking), create(StomachOrgan.LeastWorking - 0.01f));
        Assert.IsFalse(working.GetConnection(StomachReceptor.UniqueId, EatEffector.UniqueId)!.IsUseless);
        Assert.IsTrue(dormant.GetConnection(StomachReceptor.UniqueId, EatEffector.UniqueId)!.IsUseless);
        Assert.IsEmpty(new Brain(this.world, dormant.Body).Connections);

        // Its size still drifts, so some of its children's work again.
        Random random = new(1);
        List<Phenotype> children = [.. Enumerable.Range(0, 50).Select(_ => Phenotype.ChildOf(dormant, dormant, this.world, [], random))];
        Assert.IsTrue(children.Any(child => child.Body.Stomach is not null));
        Assert.IsTrue(children.Any(child => child.Body.Stomach is null));
    }


    [TestMethod]
    public void DormantStomachsCanBeLostLikeAnyOther()
    {
        Settings.Named("loseStomachChance")![this.world] = 1;
        var dormant = new Phenotype(new(new([])), this.world).With(new TestMutation("stomach", (body, builder) =>
        {
            var organ = builder.AddOrgan<StomachOrgan>(StomachOrgan.UniqueId, body, (nameof(StomachOrgan.Size), new(StomachOrgan.Smallest)), (nameof(StomachOrgan.MeatEatingEfficiency), new(1)), (nameof(StomachOrgan.DigestionSpeed), new(1)));
            builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, organ);
        }));

        // Nearly all of them, since how mutable each child is comes into it too.
        Random random = new(1);
        var lost = Enumerable.Range(0, 20).Count(_ => Phenotype.ChildOf(dormant, dormant, this.world, [MutationType<LoseStomachMutation>.Instance], random).Body.Find(StomachOrgan.UniqueId) is null);
        Assert.IsGreaterThan(14, lost);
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
    public void CorpsesAreRicherTheMoreEnergyThereWasButNotForWhatWasEaten()
    {
        // All there's usually room for.
        var usual = Create(stomach: null).UsualCapacity;
        Assert.AreEqual(this.rules.CorpseRichness, Create(stomach: null, energy: 0).LeaveCorpse().Richness, 0.001f);
        Assert.AreEqual(this.rules.CorpseRichness + this.rules.CorpseEnergyRichness, Create(stomach: null, energy: usual).LeaveCorpse().Richness, 0.001f);

        // However plentiful energy is.
        this.world.Rules.EnergyMultiplier *= 2;
        Assert.AreEqual(this.rules.CorpseRichness, Create(stomach: null, energy: 0).LeaveCorpse().Richness, 0.001f);

        this.rules.DigestedEnergyPerArea = 0;
        AddCorpse();
        var carnivore = Create(stomach: 1);
        LiveFor(carnivore, 2);
        Assert.IsGreaterThan(0, carnivore.Body.Stomach!.Contents);
        Assert.AreEqual((this.rules.CorpseRichness + (this.rules.CorpseEnergyRichness * carnivore.Energy / usual)) * float.Exp2(-1 / this.rules.HalfCorpseStomach), carnivore.LeaveCorpse().Richness, 0.001f);
    }

    [TestMethod]
    public void HowPlentifulEnergyIsChangesHowFillingMeatIsAndNotWhatComesOfIt()
    {
        float fill()
        {
            this.rules.DigestedEnergyPerArea = 0;
            var corpse = AddCorpse();
            var sabpole = Create(stomach: 1, energy: 0.1f);
            // Not long enough to fill it either time.
            LiveFor(sabpole, 0.5f);
            this.world.Grid.RemoveCorpse(corpse);

            var stomach = sabpole.Body.Stomach!;
            var contents = stomach.Contents;
            this.rules.DigestedEnergyPerArea = 0.01f;
            LiveFor(sabpole, 1);
            Assert.AreEqual((contents - stomach.Contents) * corpse.Richness * this.rules.StomachEnergy * stomach.GetDigestionEfficiency(sabpole), sabpole.Eaten, 0.001f);

            return contents;
        }

        var before = fill();
        this.world.Rules.EnergyMultiplier *= 2;
        Assert.AreEqual(before * 2, fill(), 0.01f);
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
        // So that there's room for all of it.
        this.rules.MeatFilling = 0.1f;
        AddCorpse();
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

        scent.Smell(sabpole, 0.1f);
        Assert.AreEqual(0, scent.Strength);

        var settings = this.world.Get<ScentSettings>();
        AddCorpse(richness: settings.HalfScentMeat / Circle.Area(1));
        scent.Smell(sabpole, 0.1f);
        Assert.AreEqual(0.5f - (8 / settings.MeatScentReach), scent.Strength, 0.001f);
        Assert.AreEqual(0, sabpole.GetBearing(scent.Source), 0.001f);
    }

    [TestMethod]
    public void StomachsCanBeGainedOnceAndLost()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random).Mutate<GainFinsMutation>(SabpoleBody.UniqueId, random);
        var gained = founder.Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random);
        Assert.IsNotNull(gained.Body.Stomach);
        Assert.HasCount(1, gained.Body.Stomach.Children);

        var type = (MutationType<GainStomachMutation>)MutationType<GainStomachMutation>.Instance;
        Assert.IsNull(type.Create(new(type, TestWorld.Default, gained, gained.Body, random)));

        var lost = gained.Mutate<LoseStomachMutation>(StomachOrgan.UniqueId, random);
        Assert.IsNull(lost.Body.Stomach);
        Assert.HasCount(founder.Body.GetOrgans<ConnectionOrgan>().Count(), lost.Body.GetOrgans<ConnectionOrgan>().ToList());
    }

    [TestMethod]
    public void StomachsComeWithFinsButEachIsLostByItself()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random);
        var finned = founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, random);

        foreach (var before in new[] { founder, finned })
        {
            var gained = before.Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random);
            Assert.HasCount(1, gained.Body.GetOrgans<FinsOrgan>().ToList());
            Assert.IsNotNull(gained.Body.Find(ThrustEffector.UniqueId));

            var finless = gained.Mutate<LoseFinsMutation>(FinsOrgan.UniqueId, random);
            Assert.IsNull(finless.Body.Find(FinsOrgan.UniqueId));
            Assert.IsNotNull(finless.Body.Stomach);

            var herbivore = gained.Mutate<LoseStomachMutation>(StomachOrgan.UniqueId, random);
            Assert.IsNull(herbivore.Body.Stomach);
            Assert.IsNotNull(herbivore.Body.Find(FinsOrgan.UniqueId));
        }

        // Those from before stomachs came with fins still don't.
        var type = MutationType<GainStomachMutation>.Instance;
        MutationContext context = new(type, TestWorld.Default, founder, founder.Body, random);
        Assert.IsNull(founder.With(new GainStomachMutation(context.CreateOrigin(), BlankWires.None)).Body.Find(FinsOrgan.UniqueId));
    }
}