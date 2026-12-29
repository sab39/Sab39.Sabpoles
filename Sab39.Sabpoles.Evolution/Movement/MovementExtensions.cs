using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

public static class MovementExtensions
{
    extension(BodyBuilder builder)
    {
        /// <summary>
        /// Adds a <see cref="ThrustEffector"/>, for whatever swims or holds still, and a connection that makes it swim when it's not on a plant and
        /// hold still when it's mostly on one.
        /// </summary>
        public void AddThrust()
        {
            builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, builder.Body);
            builder.Connect(PlantsReceptor.UniqueId, ThrustEffector.UniqueId, -0.3f);
        }
    }
}
