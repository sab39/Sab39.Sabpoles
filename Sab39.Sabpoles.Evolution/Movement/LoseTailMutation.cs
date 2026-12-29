using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses its <see cref="TailOrgan"/> altogether, with the <see cref="TurnEffector"/>, and the <see cref="ThrustEffector"/> too unless there are
/// <see cref="FinsOrgan"/> that use it.
/// </summary>
/// <remarks>
/// The neuron that came with the tail goes by itself, for want of anything to do, unless it's come to be connected to something else.
/// </remarks>
[Mutation]
public sealed class LoseTailMutation(MutationContext<TailOrgan> context) : MutationBase<TailOrgan>(context), IMutation<LoseTailMutation>
{
    public static string Name => "lose its tail";

    public static float Likelihood => 0.01f;

    public static LoseTailMutation? Create(MutationContext context) => new(context.For<TailOrgan>());

    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

    public override void ApplyTo(TailOrgan tail, BodyBuilder builder)
    {
        builder.RemoveOrgan(tail, this.undone);
        builder.RemoveOrgan(ThrustEffector.UniqueId, this.undone);
        builder.RemoveOrgan(TurnEffector.UniqueId, this.undone);
    }
}
