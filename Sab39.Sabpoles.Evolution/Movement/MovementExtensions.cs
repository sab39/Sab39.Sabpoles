namespace Sab39.Sabpoles.Evolution.Movement;

public static class MovementExtensions
{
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
