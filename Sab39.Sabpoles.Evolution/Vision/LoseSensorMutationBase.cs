using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What losing rods and losing a cone have in common. An eye with nothing left to see by goes altogether.
/// </summary>
public abstract class LoseSensorMutationBase<TSensor>(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<TSensor>(origin)
    where TSensor : SensorBase
{
    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(TSensor sensor, BodyBuilder builder)
    {
        var eye = sensor.Parent;
        builder.RemoveOrgan(sensor, Undone);
        if (!eye.Children.OfType<SensorBase>().Any()) builder.RemoveOrgan(eye, builder.GetAddedBy(eye.Id));
    }
}
