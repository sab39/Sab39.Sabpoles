using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses <see cref="FinsOrgan"/> altogether.
/// </summary>
[Mutation]
public sealed class LoseFinsMutation(MutationContext<FinsOrgan> context, OrganRemoval removal) : MutationBase<FinsOrgan>(context), IMutation<LoseFinsMutation>
{
    public static string Name => "lose fins";

    public static float Likelihood => 0.01f;

    public static LoseFinsMutation? Create(MutationContext context)
        => context.Sabpole.Mutations.Remove(context.Organ.Id) is { } removal ? new(context.For<FinsOrgan>(), removal) : null;

    public override IReadOnlyList<OrganRemoval> Removals { get; } = [removal];
}
