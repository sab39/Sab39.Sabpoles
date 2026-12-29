using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains <see cref="RodsOrgan"/> in an eye without any, and a weak connection from them to somewhere.
/// </summary>
[Mutation]
public sealed class GainRodsMutation(MutationContext<EyeOrgan> context, NewConnection connection) : MutationBase<EyeOrgan>(context), IMutation<GainRodsMutation>
{
    public static string Name => "gain rods";

    public static float Likelihood => 0.04f / 3;

    public static GainRodsMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(RodsOrgan.GetId(context.Organ.Id)) is null && NewConnection.Pick(context.Sabpole.Body, context.Random) is { } connection
            ? new(context.For<EyeOrgan>(), connection)
            : null;

    private readonly NewConnection connection = connection;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => builder.Connect(RodsOrgan.AddTo(eye, builder).Id, this.connection.Target, this.connection.Weight);
}
