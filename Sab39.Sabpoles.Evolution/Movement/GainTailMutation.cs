using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains a <see cref="TailOrgan"/>, as short as a tail can be.
/// </summary>
[Mutation]
public sealed class GainTailMutation(MutationContext<SabpoleBody> context) : MutationBase<SabpoleBody>(context), IMutation<GainTailMutation>
{
    public static string Name => "gain a tail";

    public static float Likelihood => 0.04f;

    public static GainTailMutation? Create(MutationContext context)
        => context.Sabpole.Mutations.HasOrgan(TailOrgan.UniqueId) ? null : new(context.For<SabpoleBody>());

    public override IReadOnlyList<OrganAddition> Additions { get; }
        = [OrganAddition.Of<TailOrgan>(TailOrgan.UniqueId).WithGene(nameof(TailOrgan.Length), new(TailOrgan.Shortest))];
}
