using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains a <see cref="ConeOrgan"/> in an eye, and a weak connection from it to somewhere.
/// </summary>
[Mutation]
public sealed class GainConeMutation(MutationOrigin origin, NewConnection connection, NewCone cone) : MutationBase<EyeOrgan>(origin), IMutation<GainConeMutation>
{
    public static string Name => "gain a cone";

    public static float Likelihood => 0.04f * 2 / 3;

    public static float DistanceWeight => 1.5f;

    public static GainConeMutation? Create(MutationContext context)
        => NewConnection.Pick(context.World, context.Sabpole.Body, context.Random) is { } connection ? new(context.CreateOrigin(), connection, NewCone.Pick(context.World, context.Sabpole.Mutations.Hue, context.Random)) : null;

    public NewConnection Connection { get; } = connection;

    public NewCone Cone { get; } = cone;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => builder.Connect(ConeOrgan.AddTo(eye, Id.GetOrganId(), Cone, builder).Id, Connection.Target, Connection.Weight);
}
