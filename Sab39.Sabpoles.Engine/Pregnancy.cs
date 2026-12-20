namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A child on the way: who it will be, and how far it has grown.
/// </summary>
public sealed class Pregnancy(Genome childGenome)
{
    public Genome ChildGenome { get; } = childGenome;

    /// <summary>
    /// How big the child has grown. It grows along its own growth curve, so its size at birth comes
    /// from its genes and how long the pregnancy lasted.
    /// </summary>
    public float FetusRadius { get; private set; } = WorldRules.ConceptionRadius;

    /// <summary>
    /// The energy growing the child has cost the mother so far.
    /// </summary>
    public float Cost { get; private set; }

    /// <summary>
    /// Grows the child for <paramref name="seconds"/>, returning the energy that cost.
    /// </summary>
    public float Advance(float seconds)
    {
        var grown = Growth.Grow(FetusRadius, ChildGenome, seconds);
        var cost = Growth.Cost(FetusRadius, grown);
        FetusRadius = grown;
        Cost += cost;

        return cost;
    }
}
