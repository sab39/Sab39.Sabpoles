using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Loses one of an eye's cones.
/// </summary>
[Mutation]
public sealed class LoseConeMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : LoseSensorMutationBase<ConeOrgan>(origin, undone), IMutation<LoseConeMutation>, IUndoingMutation
{
    public static string Name => "lose a cone";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 1.5f;

    public static LoseConeMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);
}
