using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Loses a connection that's so weak that it hardly does anything.
/// </summary>
[Mutation]
public sealed class LoseConnectionMutation(MutationContext<ConnectionOrgan> context) : MutationBase<ConnectionOrgan>(context), IMutation<LoseConnectionMutation>
{
    /// <summary>
    /// How close to zero its weight has to be.
    /// </summary>
    private const float Weak = 0.05f;

    public static string Name => "lose a connection";

    public static float Likelihood => 0.05f;

    public static LoseConnectionMutation? Create(MutationContext context)
        => context.For<ConnectionOrgan>() is var connection && float.Abs(connection.Organ.Weight.Value) < Weak ? new(connection) : null;

    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder) => builder.RemoveOrgan(connection, this.undone);
}
