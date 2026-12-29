using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses its <see cref="TailOrgan"/> altogether.
/// </summary>
[Mutation]
public sealed class LoseTailMutation(MutationContext<TailOrgan> context, OrganRemoval removal) : MutationBase<TailOrgan>(context), IMutation<LoseTailMutation>
{
    public static string Name => "lose its tail";

    public static float Likelihood => 0.01f;

    public static LoseTailMutation? Create(MutationContext context)
        => context.Sabpole.Mutations.Remove(context.Organ.Id) is { } removal ? new(context.For<TailOrgan>(), removal) : null;

    public override IReadOnlyList<OrganRemoval> Removals { get; } = [removal];
}
