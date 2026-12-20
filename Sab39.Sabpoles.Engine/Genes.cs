using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every scalar gene there is: the traits, and a dimorphism gene for each.
/// </summary>
public static class Genes
{
    /// <summary>
    /// Body colour, in degrees round the colour wheel.
    /// </summary>
    public static GeneDescriptor Hue { get; } = new(nameof(Hue), 0, 360, 15, isCircular: true);

    /// <summary>
    /// The size growth heads towards, in world units of radius.
    /// </summary>
    public static GeneDescriptor AdultRadius { get; } = new(nameof(AdultRadius), 1.5f, 8, 0.1f);

    /// <summary>
    /// How fast it grows, as the fraction of the remaining way to adult size covered per second.
    /// </summary>
    /// <remarks>
    /// So growth is fast while small and slows as it nears adult size. It runs in the womb too,
    /// which is what makes a newborn's size depend on both this and how long the pregnancy lasted.
    /// </remarks>
    public static GeneDescriptor GrowthRate { get; } = new(nameof(GrowthRate), 0.01f, 1, 0.01f);

    /// <summary>
    /// How much plant it eats per second while eating, in units of plant area.
    /// </summary>
    /// <remarks>
    /// The founders' 8 is calibrated against the fixed-size plants before growing ones: an adult
    /// founder swimming across a radius-1 plant at the starting speed, at a random offset, gets on
    /// average about 94% of it, where it used to eat the whole thing if it ate at all.
    /// </remarks>
    public static GeneDescriptor EatingEfficiency { get; } = new(nameof(EatingEfficiency), 0.1f, 40, 0.2f);

    /// <summary>
    /// How strong its swimming muscles are, as a multiple of
    /// <see cref="WorldRules.MaxSwimAcceleration"/>. Swimming costs energy in proportion too.
    /// </summary>
    /// <remarks>
    /// Shown as the size of its fins.
    /// </remarks>
    public static GeneDescriptor MuscleStrength { get; } = new(nameof(MuscleStrength), 0.05f, 4, 0.1f);

    /// <summary>
    /// How long its tail is. Mostly it scales how hard it can turn
    /// deliberately, as a multiple of <see cref="WorldRules.MaxTurnAcceleration"/>; as a side
    /// effect, it also scales how strongly the tail turns it to face the way it is moving. See
    /// <see cref="WorldRules.TailStabilityPerLength"/>.
    /// </summary>
    public static GeneDescriptor TailLength { get; } = new(nameof(TailLength), 0.25f, 3, 0.1f);

    /// <summary>
    /// The genes that are characteristics in their own right, as opposed to dimorphism genes.
    /// </summary>
    /// <remarks>
    /// After the properties above, so they are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<GeneDescriptor> Traits { get; } = [Hue, AdultRadius, GrowthRate, EatingEfficiency, MuscleStrength, TailLength];

    /// <summary>
    /// Each trait's dimorphism gene: how far, from 0 to 1, a child gets that trait from one parent
    /// picked at random rather than the midpoint of both.
    /// </summary>
    /// <remarks>
    /// At 0 the child gets the midpoint; at 1, exactly the picked parent's value; between, a
    /// weighted average, so 0.5 is 75/25 towards the picked parent. See <see cref="Genome.Cross"/>.
    /// </remarks>
    private static FrozenDictionary<GeneDescriptor, GeneDescriptor> dimorphisms { get; }
        = Traits.ToFrozenDictionary(trait => trait, trait => new GeneDescriptor($"{trait.Name}Dimorphism", 0, 1, 0.02f));

    public static GeneDescriptor DimorphismOf(GeneDescriptor trait) => dimorphisms[trait];

    public static bool IsDimorphism(GeneDescriptor gene) => !Traits.Contains(gene);

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<GeneDescriptor> All { get; } = [.. Traits, .. Traits.Select(DimorphismOf)];
}
