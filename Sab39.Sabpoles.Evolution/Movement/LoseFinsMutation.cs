using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses <see cref="FinsOrgan"/> altogether, and the <see cref="ThrustEffector"/> too unless there's a <see cref="TailOrgan"/> that uses it.
/// </summary>
[Mutation]
public sealed class LoseFinsMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<FinsOrgan>(origin), IMutation<LoseFinsMutation>, IUndoingMutation
{
    public static string Name => "lose fins";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 3;

    public static LoseFinsMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(FinsOrgan fins, BodyBuilder builder)
    {
        builder.RemoveOrgan(fins, Undone);
        builder.RemoveOrgan(ThrustEffector.UniqueId, Undone);
    }
}
