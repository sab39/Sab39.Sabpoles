using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains a <see cref="ConeOrgan"/> in an eye, and a weak connection from it to somewhere.
/// </summary>
[Mutation]
public sealed class GainConeMutation(MutationContext<EyeOrgan> context, NewConnection connection) : MutationBase<EyeOrgan>(context), IMutation<GainConeMutation>
{
    public static string Name => "gain a cone";

    public static float Likelihood => 0.04f * 2 / 3;

    public static GainConeMutation? Create(MutationContext context)
        => NewConnection.Pick(context.Sabpole.Body, context.Random) is { } connection ? new(context.For<EyeOrgan>(), connection) : null;

    private readonly NewConnection connection = connection;

    private readonly NewCone cone = NewCone.Pick(context.Sabpole.Mutations.Hue, context.Random);

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => builder.Connect(ConeOrgan.AddTo(eye, Id.GetOrganId(), this.cone, builder).Id, this.connection.Target, this.connection.Weight);
}
