using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Loses a connection that's so weak that it hardly does anything.
/// </summary>
[Mutation]
public sealed class LoseConnectionMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConnectionOrgan>(origin), IMutation<LoseConnectionMutation>
{
    /// <summary>
    /// How close to zero its weight has to be.
    /// </summary>
    private const float Weak = 0.05f;

    public static string Name => "lose a connection";

    public static float Likelihood => 0.05f;

    public static LoseConnectionMutation? Create(MutationContext context)
        => float.Abs(((ConnectionOrgan)context.Organ).Weight.Value) < Weak ? new(context.CreateOrigin(), context.AddedBy) : null;

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder) => builder.RemoveOrgan(connection, Undone);
}
