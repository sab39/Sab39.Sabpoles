using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
public sealed class Pregnancy(Genome childGenome)
{
    public Genome ChildGenome { get; } = childGenome;

    /// <summary>
    /// How big the child has grown. It grows along its own growth curve, but at only
    /// <see cref="FixedForNow.FetusGrowthFraction"/> of the speed, so its size at birth comes from
    /// its genes and how long the pregnancy lasted.
    /// </summary>
    public float FetusRadius { get; private set; } = WorldRules.ConceptionRadius;

    /// <summary>
    /// The energy growing the child has cost the mother so far: what decides when she gives birth.
    /// Carrying it isn't counted here.
    /// </summary>
    public float Cost { get; private set; }

    /// <summary>
    /// Grows the child for <paramref name="seconds"/>, returning the energy that cost: its growth,
    /// and carrying it, which gets dearer as it grows, and is dearer the longer its tail and the more
    /// efficient its eating.
    /// </summary>
    public float Advance(float seconds)
    {
        var grown = Growth.Grow(FetusRadius, ChildGenome, seconds * FixedForNow.FetusGrowthFraction);
        var growing = Growth.Cost(FetusRadius, grown);
        FetusRadius = grown;
        Cost += growing;

        var perArea = WorldRules.CarryingCostPerArea * (1 + (0.2f * ChildGenome.TailLength) + (0.00625f * ChildGenome.EatingEfficiency));
        var carrying = perArea * Growth.Area(FetusRadius) * seconds;

        return growing + carrying;
    }

    internal PregnancyFile ToFile() => new(FetusRadius, Cost, GenomeFiles.ToFile(ChildGenome));

    internal static Pregnancy FromFile(PregnancyFile file)
        => new(GenomeFiles.FromFile(file.Child)) { FetusRadius = file.FetusRadius, Cost = file.Cost };
}
