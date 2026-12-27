using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
/// <remarks>
/// How long it takes and what it costs both go by the child alone, more for a bigger child and for a more
/// complex one, so pregnancies get longer and dearer by themselves as sabpoles evolve. It takes longer than
/// that if its mother hasn't the energy to give birth to it: see <see cref="Pace"/>.
/// </remarks>
public sealed class Pregnancy(World world, Genome childGenome, float distance)
{
    private readonly World world = world;

    public Genome ChildGenome { get; } = childGenome;

    /// <summary>
    /// How complex the child is, which goes by the world's rules as they are now.
    /// </summary>
    private float complexity => ChildGenome.Complexity(this.world);

    /// <summary>
    /// How different the child is from its mother: see <see cref="Genome.Distance"/>.
    /// </summary>
    private readonly float distance = distance;

    /// <summary>
    /// How long it's been so far, in seconds.
    /// </summary>
    private float elapsed;

    /// <summary>
    /// How much of its growing the child has done, by area, from 0 to 1.
    /// </summary>
    public float Grown { get; private set; }

    /// <summary>
    /// How long it lasts, in seconds, if the child grows at full speed all the way: so long for how big it's
    /// born, and so long again for how complex it is, neither making the other count for more.
    /// </summary>
    public float Duration
        => (this.world.Rules.PregnancySecondsPerArea * Growth.Area(ChildGenome.BirthRadius)) + (this.world.Rules.PregnancySecondsPerPart * complexity);

    public bool IsComplete => Grown >= 1;

    /// <summary>
    /// How big the child has grown: from nothing to as big as it's born, gaining area steadily.
    /// </summary>
    public float FetusRadius => ChildGenome.BirthRadius * float.Sqrt(float.Min(1, Grown));

    /// <summary>
    /// What giving birth costs the mother apart from filling the child with energy, if it were born at the size
    /// it is now, before aging and <see cref="WorldRules.EnergyMultiplier"/>: so much for its size, and so much again for how complex it is, neither making
    /// the other count for more.
    /// </summary>
    /// <remarks>
    /// What its complexity costs builds up as it grows, until it's all of it when it's ready to be born.
    /// </remarks>
    public float DeliveryCost
        => (this.world.Rules.BirthCostPerArea * Growth.Area(FetusRadius)) + (this.world.Rules.BirthCostPerPart * complexity * Grown);

    /// <summary>
    /// How much energy it takes to fill the child up at the size it is now.
    /// </summary>
    public float ChildCapacity => this.world.Rules.NewbornEnergyFraction * this.world.Rules.EnergyPerArea * ChildGenome.EnergyStorage * Growth.Area(FetusRadius);

    /// <summary>
    /// How much of the energy its mother gives it the child gets, from 0 to 1: less the more different they are.
    /// </summary>
    public float Viability => float.Max(0, 1 - (this.world.Rules.DistantChildWeakness * this.distance));

    /// <summary>
    /// How much more energy the mother can hold for carrying the child, so that she can eat for two: some of
    /// what giving birth to it would cost her now, so it grows as the child does.
    /// </summary>
    public float ExtraCapacity => this.world.Rules.PregnantCapacityFraction * ((DeliveryCost / this.world.EnergyMultiplier) + ChildCapacity);

    /// <summary>
    /// How fast the child grows, from 0 for not at all to 1 for full speed, for a mother with this much
    /// energy who pays this many times what everything costs.
    /// </summary>
    /// <remarks>
    /// Full speed while she could comfortably survive giving birth to it at the size it is now, and slower
    /// the nearer that would come to killing her, so that it waits for her to eat rather than outgrowing what
    /// she can afford. But only for so long. Once it's been as long as it should have taken, however fast it
    /// has to grow at least speeds up steadily, until it's at full speed whatever that does to her.
    /// </remarks>
    public float Pace(float energy, float costFactor)
    {
        var patience = this.world.Rules.PregnancyPatience;
        if (patience <= 0) return 1;

        var birth = (DeliveryCost * costFactor) + ChildCapacity;
        var comfortable = birth * (1 + this.world.Rules.PregnancyComfort);
        if (energy >= comfortable) return 1;

        var readiness = energy <= birth ? 0 : (energy - birth) / (comfortable - birth);
        var impatience = float.Clamp((this.elapsed - Duration) / patience, 0, 1);

        return float.Max(readiness, impatience);
    }

    /// <summary>
    /// Carries the child for <paramref name="seconds"/>, returning what that costs its mother, before
    /// aging and <see cref="WorldRules.EnergyMultiplier"/>.
    /// </summary>
    /// <remarks>
    /// That's all of its growth, from nothing, and carrying it: what it would cost it just to be alive at the
    /// size it is, its brain included, and some of what it could spend on exerting itself. All of it is a little dearer the more
    /// different the child is from its mother. So waiting isn't free, since she's still carrying it.
    /// </remarks>
    /// <param name="energy">How much energy its mother has.</param>
    /// <param name="costFactor">How many times what something costs she really pays, by her age and how plentiful energy is.</param>
    public float Advance(float seconds, float energy, float costFactor)
    {
        var from = FetusRadius;
        Grown = float.Min(1, Grown + (Pace(energy, costFactor) * seconds / Duration));
        this.elapsed += seconds;
        var to = FetusRadius;

        // It isn't willing to eat yet, or able to.
        var perArea = Sabpole.UpkeepPerArea(this.world, ChildGenome, willingnessToEat: 0)
            + (Sabpole.BrainCost(this.world, ChildGenome) / Growth.Area(ChildGenome.AdultRadius))
            + (this.world.Rules.CarriedExertion * Sabpole.FullExertionPerArea(this.world, ChildGenome));
        var carrying = perArea * Growth.Area(to) * seconds;

        return (Growth.Cost(this.world, from, to) + carrying) * (1 + (this.world.Rules.DistantChildPremium * this.distance));
    }

    internal PregnancyFile ToFile() => new(this.elapsed, this.distance, GenomeFiles.ToFile(ChildGenome), Grown);

    /// <remarks>
    /// One saved before children could wait has grown for as long as it's been.
    /// </remarks>
    internal static Pregnancy FromFile(World world, PregnancyFile file)
    {
        Pregnancy pregnancy = new(world, GenomeFiles.FromFile(file.Child), file.Distance) { elapsed = file.Elapsed };
        pregnancy.Grown = file.Grown ?? float.Min(1, file.Elapsed / pregnancy.Duration);

        return pregnancy;
    }
}
