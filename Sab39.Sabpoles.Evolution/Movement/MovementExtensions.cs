using Sab39.Sabpoles.Evolution.Brains;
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
        /// <remarks>
        /// Gently, at under a third of full effort, so that it takes learning or evolution to do either hard enough to cost much.
        /// </remarks>
        public void AddThrust()
        {
            builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, builder.Body);
            builder.Connect(PlantsReceptor.UniqueId, ThrustEffector.UniqueId, -0.3f);
        }
    }

    extension(Sabpole sabpole)
    {
        /// <summary>
        /// How hard it is swimming forward, from 0 to 1.
        /// </summary>
        public float Thrust => float.Max(0, sabpole.Brain[ThrustEffector.UniqueId]);

        /// <summary>
        /// How hard it's trying to hold still, from 0 to 1.
        /// </summary>
        public float Holding => float.Max(0, -sabpole.Brain[ThrustEffector.UniqueId]);

        /// <summary>
        /// How hard it's turning, from -1 to 1: positive is clockwise on screen.
        /// </summary>
        public float Turn => sabpole.Brain[TurnEffector.UniqueId];
    }
}
