using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains <see cref="RodsOrgan"/> in an eye without any, and a weak connection from them to somewhere.
/// </summary>
[Mutation]
public sealed class GainRodsMutation(MutationOrigin origin, NewConnection connection) : MutationBase<EyeOrgan>(origin), IMutation<GainRodsMutation>
{
    public static string Name => "gain rods";

    public static float Likelihood => 0.04f / 3;

    public static float DistanceWeight => 1.5f;

    public static GainRodsMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(RodsOrgan.GetId(context.Organ.Id)) is null && NewConnection.Pick(context.World, context.Sabpole.Body, context.Random) is { } connection
            ? new(context.CreateOrigin(), connection)
            : null;

    public NewConnection Connection { get; } = connection;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => builder.Connect(RodsOrgan.AddTo(eye, builder).Id, Connection.Target, Connection.Weight);
}
