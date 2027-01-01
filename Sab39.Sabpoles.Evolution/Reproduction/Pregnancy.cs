using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
/// <remarks>
/// How long it takes and what it costs both go by the child alone, more for a bigger child and for a more
/// complex one, so pregnancies get longer and dearer by themselves as sabpoles evolve. It takes longer than
/// that if its mother hasn't the energy to give birth to it: see <see cref="GetReadiness"/>.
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

    /// <summary>
    /// The longest it can last, in seconds, however little energy the mother has.
    /// </summary>
    public float LongestDuration => Duration * (1 + rules.PregnancyPatienceFraction);

    /// <summary>
    /// How much of its growing the child has to have done by now, by area, from 0 to 1, whatever that does to its mother.
    /// </summary>
    /// <remarks>
    /// The power makes it speed up steadily from nothing to exactly full speed, just as time runs out. So however long she can wait, she gets worse at it
    /// all the way there.
    /// </remarks>
    private float leastGrown => float.Pow(float.Min(1, Elapsed / LongestDuration), 1 + rules.PregnancyPatienceFraction);

    /// <summary>
    /// Whether it's time for the child to be born: it's done growing, and its mother is ready or can't wait any longer.
    /// </summary>
    /// <param name="mother">Who's carrying it.</param>
    public bool IsDue(Sabpole mother) => Grown >= 1 && (Elapsed >= LongestDuration || GetReadiness(mother) >= 1);

    /// <summary>
    /// How big the child has grown: from nothing to as big as it's born, gaining area steadily.
    /// </summary>
    public float FetusRadius => Child.Body.BirthRadius * float.Sqrt(float.Min(1, Grown));

    /// <summary>
    /// What giving birth costs the mother apart from filling the child with energy, if it were born at the size
    /// it is now, before aging: so much for its size, and so much again for how complex it is, neither making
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
    public float ChildCapacity => rules.NewbornEnergyFraction * Child.Body.GetStorage(this.world) * Circle.Area(FetusRadius);

    /// <summary>
    /// How much of the energy its mother gives it the child gets, from 0 to 1: less the more different they are.
    /// </summary>
    public float Viability => float.Max(0, 1 - (rules.DistantChildWeakness * Distance));

    /// <summary>
    /// How much more energy the mother can hold for carrying the child, so that she can eat for two: most of
    /// what giving birth to it would cost her now if she hadn't aged, so it grows as the child does.
    /// </summary>
    public float ExtraCapacity => rules.PregnantCapacityFraction * (DeliveryCost + ChildCapacity);

    /// <summary>
    /// How full a mother can get who can't hold enough to be ready, before there's no use in waiting any longer. Not quite full, since she's always using some.
    /// </summary>
    private const float NearlyFull = 0.95f;

    /// <summary>
    /// How ready the mother is to give birth to the child at the size it is now, from 0 if that would kill her to 1 if she'd be well
    /// enough fed afterwards: see <see cref="ReproductionSettings.EnergyAfterBirth"/>. It only goes by how much energy she has, what's in her stomach included: see <see cref="Sabpole.Reserves"/>.
    /// </summary>
    /// <remarks>
    /// That's how fast the child grows, as a fraction of full speed, so that it waits for her to eat rather than outgrowing what
    /// she can afford. But only for so long: see <see cref="LongestDuration"/>.
    /// </remarks>
    /// <param name="mother">Who's carrying it.</param>
    public float GetReadiness(Sabpole mother)
    {
        var birth = (DeliveryCost * mother.CostFactor) + ChildCapacity;
        var enough = float.Min(birth + (rules.EnergyAfterBirth * mother.UsualCapacity), NearlyFull * mother.Capacity);

        var has = mother.Reserves;
        if (has >= enough) return 1;

        return has <= birth ? 0 : (has - birth) / (enough - birth);
    }

    /// <summary>
    /// Carries the child for <paramref name="seconds"/>, returning what that costs its mother, before
    /// aging.
    /// </summary>
    /// <remarks>
    /// That's all of its growth, from nothing, and carrying it: what it would cost it just to be alive at the
    /// size it is, its brain included, and some of what it could spend on exerting itself. All of it is a little dearer the more
    /// different the child is from its mother. So waiting isn't free, since she's still carrying it.
    /// </remarks>
    /// <param name="seconds">How long for.</param>
    /// <param name="mother">Who's carrying it.</param>
    public float Advance(float seconds, Sabpole mother)
    {
        var from = FetusRadius;
        Elapsed += seconds;
        Grown = float.Clamp(Grown + (GetReadiness(mother) * seconds / Duration), leastGrown, 1);
        var to = FetusRadius;

        var carrying = this.costs.GetCarryingCost(rules.CarriedExertion) * Circle.Area(to) * seconds;

        return (Growth.Cost(this.world, from, to) + carrying) * (1 + (rules.DistantChildPremium * Distance));
    }

    /// <summary>
    /// Puts back how far along it was when it was saved.
    /// </summary>
    internal void Restore(float elapsed, float grown) => (Elapsed, Grown) = (elapsed, grown);
}
