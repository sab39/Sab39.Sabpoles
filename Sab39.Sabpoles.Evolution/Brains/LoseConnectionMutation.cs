using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Loses a connection that's so weak that it hardly does anything.
/// </summary>
/// <remarks>
/// Losing a blank one makes no difference to anything, and happens so often that those would be most of what makes sabpoles different, so it doesn't count towards that.
/// </remarks>
[Mutation]
public sealed class LoseConnectionMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConnectionOrgan>(origin), IMutation<LoseConnectionMutation>, IUndoingMutation
{
    public static string Name => "lose a connection";

    public static float Likelihood => 0.05f;

    public static float DistanceWeight => 0.5f;

    public static float GetLikelihoodFactor(MutationContext context) => ((ConnectionOrgan)context.Organ).IsBlank ? context.World.Get<BrainSettings>().BlankLossBoost : 1;

    public static LoseConnectionMutation? Create(MutationContext context)
    {
        var connection = (ConnectionOrgan)context.Organ;
        if (float.Abs(connection.Weight.Value) >= context.World.Get<BrainSettings>().DroppableWeight) return null;

        var origin = context.CreateOrigin();
        return new(connection.IsBlank ? origin with { DistanceFactor = 0 } : origin, context.AddedBy);
    }

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder) => builder.RemoveOrgan(connection, Undone);
}
