using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses its <see cref="TailOrgan"/> altogether, with the <see cref="TurnEffector"/>, and the <see cref="ThrustEffector"/> too unless there are
/// <see cref="FinsOrgan"/> that use it.
/// </summary>
/// <remarks>
/// The neuron that came with the tail stays, but it's useless unless it's come to be connected to something else.
/// </remarks>
[Mutation]
public sealed class LoseTailMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<TailOrgan>(origin), IMutation<LoseTailMutation>, IUndoingMutation
{
    public static string Name => "lose its tail";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 3;

    public static LoseTailMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(TailOrgan tail, BodyBuilder builder)
    {
        builder.RemoveOrgan(tail, Undone);
        builder.RemoveOrgan(ThrustEffector.UniqueId, Undone);
        builder.RemoveOrgan(TurnEffector.UniqueId, Undone);
    }
}
