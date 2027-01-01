using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Loses a connection that's still blank: see <see cref="ConnectionOrgan.IsBlank"/>.
/// </summary>
/// <remarks>
/// Apart from <see cref="LoseConnectionMutation"/>, because it makes no difference to anything and happens much more often. Those would be most of what makes sabpoles different, so it counts for nothing.
/// </remarks>
[Mutation]
public sealed class LoseBlankConnectionMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConnectionOrgan>(origin), IMutation<LoseBlankConnectionMutation>, IUndoingMutation
{
    public static string Name => "lose a blank connection";

    public static float Likelihood => 0.4f;

    public static float DistanceWeight => 0;

    public static float GetLikelihoodFactor(MutationContext context) => ((ConnectionOrgan)context.Organ).IsBlank ? 1 : 0;

    public static LoseBlankConnectionMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder) => builder.RemoveOrgan(connection, Undone);
}