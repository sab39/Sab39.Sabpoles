using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Loses <see cref="FinsOrgan"/> altogether, and the <see cref="ThrustEffector"/> too unless there's a <see cref="TailOrgan"/> that uses it.
/// </summary>
[Mutation]
public sealed class LoseFinsMutation(MutationContext<FinsOrgan> context) : MutationBase<FinsOrgan>(context), IMutation<LoseFinsMutation>
{
    public static string Name => "lose fins";

    public static float Likelihood => 0.01f;

    public static LoseFinsMutation? Create(MutationContext context) => new(context.For<FinsOrgan>());

    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

    public override void ApplyTo(FinsOrgan fins, BodyBuilder builder)
    {
        builder.RemoveOrgan(fins, this.undone);
        builder.RemoveOrgan(ThrustEffector.UniqueId, this.undone);
    }
}
