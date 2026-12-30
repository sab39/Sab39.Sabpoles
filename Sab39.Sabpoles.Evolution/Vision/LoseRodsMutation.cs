using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Loses an eye's rods.
/// </summary>
[Mutation]
public sealed class LoseRodsMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : LoseSensorMutationBase<RodsOrgan>(origin, undone), IMutation<LoseRodsMutation>, IUndoingMutation
{
    public static string Name => "lose rods";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 1.5f;

    public static LoseRodsMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);
}
