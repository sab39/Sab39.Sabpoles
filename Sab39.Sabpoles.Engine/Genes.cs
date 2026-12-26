using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every scalar gene of the genome itself: the traits, and a dimorphism gene for each.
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
    public static GeneDescriptor AdultRadius { get; } = new(nameof(AdultRadius), 0.5f, 8, 0.1f);

    /// <summary>
    /// How fast it grows when it's full of energy, as the fraction of the remaining way to adult size covered
    /// per second. Proportionally slower the less full it is.
    /// </summary>
    /// <remarks>
    /// So growth is fast while small and slows as it nears adult size. Not in the womb, where it grows to
    /// <see cref="BirthSize"/> in however long the pregnancy lasts.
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
    /// They stop it as well, less hard: see <see cref="WorldRules.FinStopping"/>.
    /// </summary>
    /// <remarks>
    /// Shown as the size of its fins.
    /// </remarks>
    public static GeneDescriptor MuscleStrength { get; } = new(nameof(MuscleStrength), 0, 4, 0.1f, smallest: 0.1f);

    /// <summary>
    /// How long its tail is. Mostly it scales how hard it can turn
    /// deliberately, as a multiple of <see cref="WorldRules.MaxTurnAcceleration"/>; as a side
    /// effect, it also scales how strongly the tail turns it to face the way it is moving. See
    /// <see cref="WorldRules.TailStabilityPerLength"/>. It helps it stop too: see
    /// <see cref="WorldRules.TailStopping"/>.
    /// </summary>
    public static GeneDescriptor TailLength { get; } = new(nameof(TailLength), 0, 3, 0.1f, smallest: 0.6f);

    /// <summary>
    /// How big it's born, as a fraction of its own adult radius. It's the child's gene, not its mother's.
    /// </summary>
    public static GeneDescriptor BirthSize { get; } = new(nameof(BirthSize), 0.1f, 0.95f, 0.02f);

    /// <summary>
    /// How much learning goes by satisfaction itself, with diminishing returns, rather than by how much better or worse
    /// than usual that is: 0 for only the second, 1 for only the first. See <see cref="Brains.Brain.Learn"/>.
    /// </summary>
    /// <remarks>
    /// It mutates very little at a time, so that it takes a lot of generations to get far from the founders' 0. Satisfaction
    /// has to evolve into something worth going by before going by it does any good.
    /// </remarks>
    public static GeneDescriptor SatisfactionAbsoluteness { get; } = new(nameof(SatisfactionAbsoluteness), 0, 1, 0.005f, beforeItExisted: 0);

    /// <remarks>
    /// After the properties above, so they are initialized by the time it reads them. Each eye's
    /// genes are a set of their own: see <see cref="EyeGenes"/>.
    /// </remarks>
    public static GeneSet Set { get; } = new([Hue, AdultRadius, GrowthRate, EatingEfficiency, MuscleStrength, TailLength, BirthSize, SatisfactionAbsoluteness]);

    public static ImmutableArray<GeneDescriptor> Traits => Set.Traits;

    public static ImmutableArray<GeneDescriptor> All => Set.All;

    public static GeneDescriptor DimorphismOf(GeneDescriptor trait) => Set.DimorphismOf(trait);

    public static bool IsDimorphism(GeneDescriptor gene) => Set.IsDimorphism(gene);
}
