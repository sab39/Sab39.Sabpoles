using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses its <see cref="TailOrgan"/> altogether.
/// </summary>
[Mutation]
public sealed class LoseTailMutation(MutationId id, OrganRemoval removal) : IMutation<LoseTailMutation>
{
    public static string Name => "lose its tail";

    public static float DefaultLikelihood => 0.25f;

    public static LoseTailMutation? Create(MutationContext context)
        => context.Existing.Remove(TailOrgan.UniqueId) is { } removal ? new(context.Id, removal) : null;

    public MutationId Id { get; } = id;

    public IReadOnlyList<OrganRemoval> Removals { get; } = [removal];
}
