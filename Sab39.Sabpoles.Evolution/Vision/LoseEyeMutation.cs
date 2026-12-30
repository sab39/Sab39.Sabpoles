using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Loses an eye, with everything in it.
/// </summary>
[Mutation]
public sealed class LoseEyeMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<EyeOrgan>(origin), IMutation<LoseEyeMutation>, IUndoingMutation
{
    public static string Name => "lose an eye";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 3;

    public static LoseEyeMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder) => builder.RemoveOrgan(eye, Undone);
}
