using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Gains a weak connection from a receptor to somewhere it didn't have one.
/// </summary>
[Mutation]
public sealed class GainConnectionMutation(MutationOrigin origin, NewConnection connection)
    : MutationBase<IReceptor>(origin), IMutation<GainConnectionMutation>
{
    public static string Name => "gain a connection";

    public static float Likelihood => 0.02f;

    public static float DistanceWeight => 0.5f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetConnectionFactor(context);

    public static GainConnectionMutation? Create(MutationContext context)
        => NewConnection.Pick(context.World, context.Sabpole.Body, (IReceptor)context.Organ, context.Random) is { } connection ? new(context.CreateOrigin(), connection) : null;

    public NewConnection Connection { get; } = connection;

    public override void ApplyTo(IReceptor source, BodyBuilder builder) => builder.Connect(source.Id, Connection.Target, Connection.Weight);
}
