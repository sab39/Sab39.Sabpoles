using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// A connection in the brain, part of whatever it goes to. It goes away if either end does.
/// </summary>
/// <remarks>
/// Its ID says what it's from and to, so there's only ever one between the same two. See <see cref="ConnectionExtensions"/> for adding them.
/// </remarks>
[Organ]
public sealed class ConnectionOrgan(OrganContext context) : OrganBase<IEffector>(context), IOrgan<ConnectionOrgan>
{
    private const string Arrow = "->";

    /// <summary>
    /// Where between what a parent was born with (0) and what it's learned (1) the weight it passes on is.
    /// </summary>
    private const float LearnedInheritance = 0.5f;

    public static string Name => "connection";

    public static OrganId GetId(OrganId source, OrganId target) => $"{source}{Arrow}{target}";

    /// <summary>
    /// The ID of the receptor it comes from.
    /// </summary>
    public OrganId Source { get; } = context.Id.Value[..context.Id.Value.LastIndexOf(Arrow, StringComparison.Ordinal)];

    /// <summary>
    /// The ID of the effector it goes to.
    /// </summary>
    public OrganId Target => Parent.Id;

    public override IReadOnlyList<OrganId> Needs => [Source];

    /// <summary>
    /// How much of the signal it passes on, as it was at birth. Negative turns it round.
    /// </summary>
    [Gene(DriftSize = 0.05f, HasDimorphism = false)]
    public Gene Weight { get; private init; }

    /// <summary>
    /// How far learning can take it from <see cref="Weight"/> before it starts being held back.
    /// </summary>
    [Gene(Min = 0, DriftSize = 0.01f, HasDimorphism = false)]
    public Gene Plasticity { get; private init; }

    /// <summary>
    /// How plastic a new connection with this weight is.
    /// </summary>
    public static float GetStartingPlasticity(float weight) => (0.25f * float.Abs(weight)) + 0.05f;

    /// <summary>
    /// How far it's moved from <see cref="Weight"/> since birth.
    /// </summary>
    public float Learned { get; set; }

    public float CurrentWeight => Weight.Value + Learned;

    public override Gene GetGeneToPassOn(GeneType type, Gene gene)
        => type.Name == nameof(Weight) ? gene with { Value = gene.Value + (Learned * LearnedInheritance) } : gene;

    public static ConnectionOrgan Create(OrganContext context) => new(context);
}
