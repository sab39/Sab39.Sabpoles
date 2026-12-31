using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains a <see cref="ConeOrgan"/> in an eye, and a weak connection from it to somewhere.
/// </summary>
[Mutation]
public sealed class GainConeMutation(MutationOrigin origin, NewConnection connection, NewCone cone, BlankWires? wires = null) : MutationBase<EyeOrgan>(origin), IMutation<GainConeMutation>
{
    public static string Name => "gain a cone";

    public static float Likelihood => 0.04f * 2 / 3;

    public static float DistanceWeight => 1.5f;

    public static GainConeMutation? Create(MutationContext context)
        => NewConnection.Pick(context.World, context.Sabpole.Body, context.Random) is { } connection ? new(context.CreateOrigin(), connection, NewCone.Pick(context.World, context.Sabpole.Mutations.Hue, context.Random), BlankWires.PickFrom(context, connection.Target)) : null;

    public NewConnection Connection { get; } = connection;

    public NewCone Cone { get; } = cone;

    /// <summary>
    /// The blank connections it comes with, or null if it's from before it did.
    /// </summary>
    public BlankWires? Wires { get; } = wires;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
    {
        var id = ConeOrgan.AddTo(eye, Id.GetOrganId(), Cone, builder).Id;
        builder.Connect(id, Connection.Target, Connection.Weight);
        Wires?.Connect(id, builder);
    }
}
