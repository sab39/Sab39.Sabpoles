using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses <see cref="FinsOrgan"/> altogether.
/// </summary>
[Mutation]
public sealed class LoseFinsMutation(MutationId id, OrganRemoval removal) : IMutation<LoseFinsMutation>
{
    public static string Name => "lose fins";

    public static float DefaultLikelihood => 0.25f;

    public static LoseFinsMutation? Create(MutationContext context)
        => context.Existing.Remove(FinsOrgan.UniqueId) is { } removal ? new(context.Id, removal) : null;

    public MutationId Id { get; } = id;

    public IReadOnlyList<OrganRemoval> Removals { get; } = [removal];
}
