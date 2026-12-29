using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains <see cref="FinsOrgan"/>, as weak as fins can be.
/// </summary>
[Mutation]
public sealed class GainFinsMutation(MutationContext<SabpoleBody> context) : MutationBase<SabpoleBody>(context), IMutation<GainFinsMutation>
{
    public static string Name => "gain fins";

    public static float Likelihood => 0.04f;

    public static GainFinsMutation? Create(MutationContext context)
        => context.Sabpole.Mutations.HasOrgan(FinsOrgan.UniqueId) ? null : new(context.For<SabpoleBody>());

    public override IReadOnlyList<OrganAddition> Additions { get; }
        = [OrganAddition.Of<FinsOrgan>(FinsOrgan.UniqueId).WithGene(nameof(FinsOrgan.Strength), new(FinsOrgan.Weakest))];
}
