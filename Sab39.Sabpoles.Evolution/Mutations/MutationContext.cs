using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What there is to go on when a mutation might happen.
/// </summary>
/// <param name="type">The type of mutation that might happen.</param>
/// <param name="sabpole">The sabpole it might happen to, as it is so far.</param>
/// <param name="organ">
/// Which of its organs it might happen to. That belongs to this sabpole, and a mutation will be passed on to others, so one can keep its ID but not
/// the organ itself.
/// </param>
/// <param name="random">Where every bit of chance has to come from, so that a run can be repeated.</param>
public class MutationContext(IMutationType type, Phenotype sabpole, IOrgan organ, Random random)
{
    public IMutationType Type { get; } = type;

    public Phenotype Sabpole { get; } = sabpole;

    public IOrgan Organ { get; } = organ;

    public Random Random { get; } = random;

    /// <summary>
    /// The same, for a mutation that knows what kind of organ it's for.
    /// </summary>
    public MutationContext<TOrgan> For<TOrgan>()
        where TOrgan : class, IOrgan
        => new(Type, Sabpole, (TOrgan)Organ, Random);
}

/// <summary>
/// What there is to go on when a mutation might happen to a <typeparamref name="TOrgan"/>.
/// </summary>
public sealed class MutationContext<TOrgan>(IMutationType type, Phenotype sabpole, TOrgan organ, Random random)
    : MutationContext(type, sabpole, organ, random)
    where TOrgan : class, IOrgan
{
    /// <inheritdoc cref="MutationContext.Organ"/>
    public new TOrgan Organ { get; } = organ;
}
