using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Claws;

/// <summary>
/// Loses a claw.
/// </summary>
[Mutation]
public sealed class LoseClawMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ClawOrgan>(origin), IMutation<LoseClawMutation>, IUndoingMutation
{
    public static string Name => "lose a claw";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 3;

    public static LoseClawMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ClawOrgan claw, BodyBuilder builder) => builder.RemoveOrgan(claw, Undone);
}