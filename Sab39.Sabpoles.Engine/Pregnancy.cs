using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
/// <remarks>
/// How long it takes and what it costs both go by the child alone, more for a bigger child and for a more
/// complex one, so pregnancies get longer and dearer by themselves as sabpoles evolve.
/// </remarks>
public sealed class Pregnancy(Genome childGenome, float distance)
{
    public Genome ChildGenome { get; } = childGenome;

    /// <summary>
    /// How different the child is from its mother: see <see cref="Genome.Distance"/>.
    /// </summary>
    private readonly float distance = distance;

    /// <summary>
    /// How long it's been so far, in seconds.
    /// </summary>
    private float elapsed;

    /// <summary>
    /// How long it lasts, in seconds.
    /// </summary>
    public float Duration { get; } = WorldRules.PregnancySecondsPerArea * Growth.Area(childGenome.BirthRadius) * childGenome.ComplexityFactor;

    public bool IsComplete => this.elapsed >= Duration;

    /// <summary>
    /// How big the child has grown: from nothing to as big as it's born, gaining area steadily.
    /// </summary>
    public float FetusRadius => ChildGenome.BirthRadius * float.Sqrt(float.Min(1, this.elapsed / Duration));

    /// <summary>
    /// What giving birth costs the mother apart from filling the child with energy, if it were born at the size
    /// it is now, before aging.
    /// </summary>
    public float DeliveryCost => WorldRules.BirthCostPerArea * Growth.Area(FetusRadius) * ChildGenome.ComplexityFactor;

    /// <summary>
    /// How much energy it takes to fill the child up at the size it is now.
    /// </summary>
    public float ChildCapacity => WorldRules.NewbornEnergyFraction * WorldRules.EnergyPerArea * Growth.Area(FetusRadius);

    /// <summary>
    /// How much more energy the mother can hold for carrying the child, so that she can eat for two: some of
    /// what giving birth to it would cost her now, so it grows as the child does.
    /// </summary>
    public float ExtraCapacity => WorldRules.PregnantCapacityFraction * (DeliveryCost + ChildCapacity);

    /// <summary>
    /// Grows the child for <paramref name="seconds"/>, returning the energy that costs its mother.
    /// </summary>
    /// <remarks>
    /// That's all of its growth, from nothing, and carrying it: what it would cost it just to be alive at the
    /// size it is, and some of what it could spend on exerting itself. All of it is a little dearer the more
    /// different the child is from its mother.
    /// </remarks>
    public float Advance(float seconds)
    {
        var from = FetusRadius;
        this.elapsed += seconds;
        var to = FetusRadius;

        var perArea = Sabpole.UpkeepPerArea(ChildGenome) + (WorldRules.CarriedExertion * Sabpole.FullExertionPerArea(ChildGenome));
        var carrying = perArea * Growth.Area(to) * seconds;

        return (Growth.Cost(from, to) + carrying) * (1 + (WorldRules.DistantChildPremium * this.distance));
    }

    internal PregnancyFile ToFile() => new(this.elapsed, this.distance, GenomeFiles.ToFile(ChildGenome));

    internal static Pregnancy FromFile(PregnancyFile file) => new(GenomeFiles.FromFile(file.Child), file.Distance) { elapsed = file.Elapsed };
}
