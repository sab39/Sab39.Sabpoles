using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What losing rods and losing a cone have in common. An eye with nothing left in it goes altogether.
/// </summary>
public abstract class LoseSensorMutationBase<TSensor>(MutationContext<TSensor> context) : MutationBase<TSensor>(context)
    where TSensor : SensorBase
{
    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

    public override void ApplyTo(TSensor sensor, BodyBuilder builder)
    {
        var eye = sensor.Parent;
        builder.RemoveOrgan(sensor, this.undone);
        if (eye.Children.Count == 0) builder.RemoveOrgan(eye, builder.GetAddedBy(eye.Id));
    }
}
