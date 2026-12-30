using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

public static class ConnectionExtensions
{
    extension(BodyBuilder builder)
    {
        /// <summary>
        /// Adds a connection, once both ends of it are there.
        /// </summary>
        /// <param name="source">The ID of a receptor.</param>
        /// <param name="target">The ID of an effector.</param>
        /// <param name="weight">What its weight starts as.</param>
        /// <param name="plasticity">What its plasticity starts as, or null to go by the weight.</param>
        public void Connect(OrganId source, OrganId target, float weight, float? plasticity = null)
            => builder.When([source, target], () => builder.AddOrgan<ConnectionOrgan>(
                ConnectionOrgan.GetId(source, target),
                builder.Body.Find(target)!,
                (nameof(ConnectionOrgan.Weight), new(weight)),
                (nameof(ConnectionOrgan.Plasticity), new(plasticity ?? ConnectionOrgan.GetStartingPlasticity(builder.World, weight)))));

        /// <summary>
        /// Copies every connection to or from some organs to those that are about to replace them.
        /// </summary>
        /// <param name="replacements">What's replacing each organ. They have to be there already.</param>
        /// <param name="factor">What to multiply the weight of each connection by.</param>
        public void CopyConnections(IReadOnlyDictionary<OrganId, OrganId[]> replacements, Func<ConnectionOrgan, float> factor)
        {
            foreach (var connection in builder.Body.GetOrgans<ConnectionOrgan>().ToList())
            {
                var isSource = replacements.TryGetValue(connection.Source, out var sources);
                var isTarget = replacements.TryGetValue(connection.Target, out var targets);
                if (!isSource && !isTarget) continue;

                foreach (var source in sources ?? [connection.Source])
                {
                    foreach (var target in targets ?? [connection.Target])
                    {
                        builder.Connect(source, target, connection.Weight.Value * factor(connection), connection.Plasticity.Value);
                    }
                }
            }
        }
    }
}
