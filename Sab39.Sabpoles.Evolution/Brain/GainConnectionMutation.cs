using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Gains a weak connection from a receptor to somewhere it didn't have one.
/// </summary>
[Mutation]
public sealed class GainConnectionMutation(MutationContext<IReceptor> context, NewConnection connection)
    : MutationBase<IReceptor>(context), IMutation<GainConnectionMutation>
{
    public static string Name => "gain a connection";

    public static float Likelihood => 0.02f;

    public static GainConnectionMutation? Create(MutationContext context)
        => NewConnection.Pick(context.Sabpole.Body, (IReceptor)context.Organ, context.Random) is { } connection ? new(context.For<IReceptor>(), connection) : null;

    private readonly NewConnection connection = connection;

    public override void ApplyTo(IReceptor source, BodyBuilder builder) => builder.Connect(source.Id, this.connection.Target, this.connection.Weight);
}
