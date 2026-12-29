using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Loses an eye, with everything in it.
/// </summary>
[Mutation]
public sealed class LoseEyeMutation(MutationContext<EyeOrgan> context) : MutationBase<EyeOrgan>(context), IMutation<LoseEyeMutation>
{
    public static string Name => "lose an eye";

    public static float Likelihood => 0.01f;

    public static LoseEyeMutation? Create(MutationContext context) => new(context.For<EyeOrgan>());

    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder) => builder.RemoveOrgan(eye, this.undone);
}
