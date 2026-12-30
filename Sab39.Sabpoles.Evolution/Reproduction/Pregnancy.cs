using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
/// <remarks>
/// How long it takes and what it costs both go by the child alone, more for a bigger child and for a more
/// complex one, so pregnancies get longer and dearer by themselves as sabpoles evolve. It takes longer than
/// that if its mother hasn't the energy to give birth to it: see <see cref="Pace"/>.
/// </remarks>
public sealed class Pregnancy(World world, Phenotype child, float distance)
{
    private readonly World world = world;

    private ReproductionSettings rules => this.world.Get<ReproductionSettings>();

    public Phenotype Child { get; } = child;

    /// <summary>
    /// What the child's body costs, which goes by the world's rules as they are now.
    /// </summary>
    private readonly BodyCosts costs = new(world, child.Body, sabpole: null);

    /// <summary>
    /// How different the child is from its mother: see <see cref="GeneticDistance"/>.
    /// </summary>
    internal float Distance { get; } = distance;

    /// <summary>
    /// How long it's been so far, in seconds.
    /// </summary>
    internal float Elapsed { get; private set; }

    /// <summary>
    /// How much of its growing the child has done, by area, from 0 to 1.
    /// </summary>
    public float Grown { get; private set; }

    /// <summary>
    /// How long it lasts, in seconds, if the child grows at full speed all the way: so long for how big it's
    /// born, and so long again for how complex it is, neither making the other count for more.
    /// </summary>
    public float Duration
        => (rules.PregnancySecondsPerArea * Circle.Area(Child.Body.BirthRadius)) + (rules.PregnancySecondsPerPart * this.costs.Complexity);

    public bool IsComplete => Grown >= 1;

    /// <summary>
    /// How big the child has grown: from nothing to as big as it's born, gaining area steadily.
    /// </summary>
    public float FetusRadius => Child.Body.BirthRadius * float.Sqrt(float.Min(1, Grown));

    /// <summary>
    /// What giving birth costs the mother apart from filling the child with energy, if it were born at the size
    /// it is now, before aging and <see cref="WorldRules.EnergyMultiplier"/>: so much for its size, and so much again for how complex it is, neither making
    /// the other count for more.
    /// </summary>
    /// <remarks>
    /// What its complexity costs builds up as it grows, until it's all of it when it's ready to be born.
    /// </remarks>
    public float DeliveryCost
        => (rules.BirthCostPerArea * Circle.Area(FetusRadius)) + (rules.BirthCostPerPart * this.costs.Complexity * Grown);

    /// <summary>
    /// How much energy it takes to fill the child up at the size it is now.
    /// </summary>
    public float ChildCapacity => rules.NewbornEnergyFraction * this.world.Get<BodySettings>().EnergyPerArea * Child.Body.EnergyStorage.Value * Circle.Area(FetusRadius);

    /// <summary>
    /// How much of the energy its mother gives it the child gets, from 0 to 1: less the more different they are.
    /// </summary>
    public float Viability => float.Max(0, 1 - (rules.DistantChildWeakness * Distance));

    /// <summary>
    /// How much more energy the mother can hold for carrying the child, so that she can eat for two: some of
    /// what giving birth to it would cost her now, so it grows as the child does.
    /// </summary>
    public float ExtraCapacity => rules.PregnantCapacityFraction * ((DeliveryCost / this.world.EnergyMultiplier) + ChildCapacity);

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
        var patience = rules.PregnancyPatience;
        if (patience <= 0) return 1;

        var birth = (DeliveryCost * costFactor) + ChildCapacity;
        var comfortable = birth * (1 + rules.PregnancyComfort);
        if (energy >= comfortable) return 1;

        var readiness = energy <= birth ? 0 : (energy - birth) / (comfortable - birth);
        var impatience = float.Clamp((Elapsed - Duration) / patience, 0, 1);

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
        Elapsed += seconds;
        var to = FetusRadius;

        var carrying = this.costs.GetCarryingCost(rules.CarriedExertion) * Circle.Area(to) * seconds;

        return (Growth.Cost(this.world, from, to) + carrying) * (1 + (rules.DistantChildPremium * Distance));
    }

    /// <summary>
    /// Puts back how far along it was when it was saved.
    /// </summary>
    internal void Restore(float elapsed, float grown) => (Elapsed, Grown) = (elapsed, grown);
}
