using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains a <see cref="TailOrgan"/>, as short as a tail can be.
/// </summary>
[Mutation]
public sealed class GainTailMutation(MutationId id) : IMutation<GainTailMutation>
{
    public static string Name => "gain a tail";

    public static GainTailMutation? Create(MutationContext context) => context.Existing.HasOrgan(TailOrgan.UniqueId) ? null : new(context.Id);

    public MutationId Id { get; } = id;

    public IReadOnlyList<OrganAddition> Additions { get; } = [OrganAddition.Of<TailOrgan>(TailOrgan.UniqueId)];
}
