using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What there is to go on when a mutation might happen.
/// </summary>
/// <param name="type">The type of mutation that might happen.</param>
/// <param name="world">The world it might happen in.</param>
/// <param name="sabpole">The sabpole it might happen to, as it is so far.</param>
/// <param name="organ">
/// Which of its organs it might happen to. That belongs to this sabpole, and a mutation will be passed on to others, so one can keep its ID but not
/// the organ itself.
/// </param>
/// <param name="random">Where every bit of chance has to come from, so that a run can be repeated.</param>
public sealed class MutationContext(IMutationType type, World world, Phenotype sabpole, IOrgan organ, Random random)
{
    public IMutationType Type { get; } = type;

    public World World { get; } = world;

    public Phenotype Sabpole { get; } = sabpole;

    public IOrgan Organ { get; } = organ;

    public Random Random { get; } = random;

    /// <summary>
    /// The mutations that added the organ, for one that undoes that.
    /// </summary>
    public ImmutableArray<MutationId> AddedBy => Sabpole.Body.GetAddedBy(Organ.Id);

    /// <summary>
    /// What a new mutation has from happening here and now, with an ID, hue shift and distance factor of its own.
    /// </summary>
    public MutationOrigin CreateOrigin()
        => new(
            MutationId.Create(Random),
            Sabpole.Mutations.NextSequence,
            Hues.RandomShift(Random) * Type.DistanceWeight,
            float.Exp(Random.NextGaussian() * World.Get<InheritanceSettings>().MutationDistanceSpread),
            Organ.Id);
}
