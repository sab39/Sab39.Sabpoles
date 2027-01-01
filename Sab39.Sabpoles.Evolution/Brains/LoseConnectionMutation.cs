using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Loses a connection that's so weak that it hardly does anything. Not one that's blank: see <see cref="LoseBlankConnectionMutation"/>.
/// </summary>
[Mutation]
public sealed class LoseConnectionMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConnectionOrgan>(origin), IMutation<LoseConnectionMutation>, IUndoingMutation
{
    public static string Name => "lose a connection";

    public static float Likelihood => 0.05f;

    public static float DistanceWeight => 0.5f;

    public static float GetLikelihoodFactor(MutationContext context) => ((ConnectionOrgan)context.Organ).IsBlank ? 0 : 1;

    public static LoseConnectionMutation? Create(MutationContext context)
        => float.Abs(((ConnectionOrgan)context.Organ).Weight.Value) < context.World.Get<BrainSettings>().DroppableWeight ? new(context.CreateOrigin(), context.AddedBy) : null;

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder) => builder.RemoveOrgan(connection, Undone);
}
