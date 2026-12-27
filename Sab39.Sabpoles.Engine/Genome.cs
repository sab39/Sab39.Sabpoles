using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a sabpole inherited: fixed for its whole life.
/// </summary>
/// <remarks>
/// The scalar genes, one value per entry in <see cref="Genes.All"/> in the same order, and the
/// blueprint of the brain it was born with.
/// </remarks>
public sealed class Genome
{
    private readonly ImmutableArray<float> values;

    internal Genome(ImmutableArray<float> values, BrainBlueprint brain, int generation)
    {
        this.values = values;
        Brain = brain;
        Generation = generation;
    }

    /// <summary>
    /// How many generations it is from the founders: 0 for a founder, and one more than the later
    /// of its parents for a child. Not a gene, just a record kept for watching.
    /// </summary>
    public int Generation { get; }

    public float this[GeneDescriptor gene] => this.values[Genes.Set.IndexOf(gene)];

    public float Hue => this[Genes.Hue];
    public float AdultRadius => this[Genes.AdultRadius];
    public float GrowthRate => this[Genes.GrowthRate];
    public float EatingEfficiency => this[Genes.EatingEfficiency];
    public float MuscleStrength => this[Genes.MuscleStrength];
    public float TailLength => this[Genes.TailLength];

    public float BirthSize => this[Genes.BirthSize];

    public float SatisfactionAbsoluteness => this[Genes.SatisfactionAbsoluteness];

    public float Mutability => this[Genes.Mutability];
    public float FertileDistance => this[Genes.FertileDistance];
    public float EnergyStorage => this[Genes.EnergyStorage];

    /// <summary>
    /// How heavy it is for its size: 1, and more the more energy it can hold.
    /// </summary>
    public float Density(World world) => 1 + (world.Rules.StorageMass * (EnergyStorage - 1));

    public BrainBlueprint Brain { get; }

    /// <summary>
    /// The same genome with nothing in its brain that's only there for satisfaction, for good: see <see cref="BrainBlueprint.WithoutSatisfaction"/>.
    /// </summary>
    internal Genome WithoutSatisfaction()
    {
        // Built again as an ordinary one, so that satisfaction can still evolve if it stops being hardcoded.
        var brain = Brain.WithoutSatisfaction;
        return new(this.values, new(brain.Hidden, brain.Connections, brain.Eyes), Generation);
    }

    /// <summary>
    /// How big it's born, by radius.
    /// </summary>
    public float BirthRadius => BirthSize * AdultRadius;

    /// <summary>
    /// How complex it is, as how many parts it has: every hidden neuron, eye's rods and cone, and muscles and
    /// a tail if it has them. What eyes have counts for more the more eyes there are, as they do for
    /// <see cref="EyeBurden"/>.
    /// </summary>
    public float Complexity(World world)
    {
        // Shared out evenly, so that it doesn't matter which eye came first.
        var perSensor = Brain.Eyes.IsEmpty ? 0 : EyeBurden(world) / Brain.Eyes.Length;

        return Brain.Live(world).Hidden.Length + (Brain.Sensors.Length * perSensor) + (MuscleStrength > 0 ? 1 : 0) + (TailLength > 0 ? 1 : 0);
    }

    /// <summary>
    /// How much its eyes cost it, as a multiple of what one eye would: each counts for
    /// <see cref="WorldRules.EyeCostGrowth"/> times as much as the one before.
    /// </summary>
    public float EyeBurden(World world)
    {
        var (total, next) = (0f, 1f);
        for (var i = 0; i < Brain.Eyes.Length; i++)
        {
            total += next;
            next *= world.Rules.EyeCostGrowth;
        }

        return total;
    }

    /// <summary>
    /// A child's genome: every trait inherited as its dimorphism gene says, every dimorphism gene the
    /// midpoint of the parents', then everything mutated; and the brain crossed.
    /// </summary>
    /// <remarks>
    /// See <see cref="GeneSet.Cross"/> for the scalar genes and <see cref="BrainBlueprint.Cross"/>
    /// for the brain and eyes. The brains crossed are what
    /// each parent passes on, from <see cref="Brain.Seed"/> - somewhere between what it was born
    /// with and what it has learned - rather than its own blueprint. The child's own hue comes first,
    /// since cones can be relative to it.
    ///
    /// Anything only one parent has is all or nothing, with the same chance of being kept for all of it. That's
    /// whatever chance makes the child end up, on average, with as much as the more complex parent has, before
    /// mutation (see <see cref="FixedForNow.ComplexityGrowth"/>). So if only one of them has anything the
    /// other doesn't, it's all kept, and if each has as much as the other, half of it is.
    /// </remarks>
    public static Genome Cross(World world, Genome mother, BrainBlueprint motherBrain, Genome father, BrainBlueprint fatherBrain)
    {
        var bodies = Genes.Set.OnlyIn(mother.values, father.values);
        var brains = BrainBlueprint.OnlyIn(motherBrain, fatherBrain);
        var (onlyMother, onlyFather) = (bodies.First + brains.First, bodies.Second + brains.Second);
        var keepChance = (1 + world.FixedForNow.ComplexityGrowth) * int.Max(onlyMother, onlyFather) / float.Max(1, onlyMother + onlyFather);
        var keep = () => world.Randomness.Chance(keepChance);

        var mutability = Genes.Mutability.Midpoint(mother.Mutability, father.Mutability);

        var values = Genes.Set.Cross(world, mother.values, father.values, keep, mutability);
        var hue = values[Genes.Set.IndexOf(Genes.Hue)];

        return new(
            values,
            BrainBlueprint.Cross(world, motherBrain.WithConesShifted(mother.Hue, hue), fatherBrain.WithConesShifted(father.Hue, hue), hue, keep, mutability),
            int.Max(mother.Generation, father.Generation) + 1);
    }

    /// <summary>
    /// How different two sabpoles are, from 0 for identical to around 1 for as different as can be, given the
    /// brains to compare.
    /// </summary>
    /// <remarks>
    /// The average over every inherited number alike: each scalar gene, scaled by its range, and each
    /// brain weight and eye gene, and anything only one of them has, as
    /// <see cref="BrainBlueprint.Differences"/> scales them. Averaged rather than added up, so that a
    /// difference counts for less the more complex they are. Otherwise a thriving population makes itself
    /// infertile just by evolving, since the more there is to them the more there is to differ in.
    ///
    /// For parents, the brains are the ones they would pass on, from <see cref="Brain.Seed"/>, partway
    /// between birth and what they have learned, so that similar "personalities" are more
    /// compatible. To revisit.
    /// </remarks>
    public static float Distance(World world, Genome first, BrainBlueprint firstBrain, Genome second, BrainBlueprint secondBrain)
        => Genes.Set.Differences(world, first.values, second.values).Concat(firstBrain.Differences(world, secondBrain)).Average();
}
