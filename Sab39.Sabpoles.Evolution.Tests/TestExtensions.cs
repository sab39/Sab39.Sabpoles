using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

public static class TestExtensions
{
    extension(Phenotype sabpole)
    {
        /// <summary>
        /// Another sabpole just like this one, but with one more mutation. This one stays as it is.
        /// </summary>
        public Phenotype With(IMutation mutation)
        {
            Phenotype other = new(sabpole.Genome, TestWorld.Default, sabpole.HueShift);
            other.Add(mutation);

            return other;
        }

        /// <summary>
        /// The same sabpole after a particular type of mutation has happened to one of its organs, however unlikely that is.
        /// </summary>
        public Phenotype Mutate<TMutation>(OrganId organ, Random random)
            where TMutation : class, IMutation<TMutation>
        {
            var type = (MutationType<TMutation>)MutationType<TMutation>.Instance;
            var mutation = type.Create(new(type, TestWorld.Default, sabpole, sabpole.Body.Find(organ)!, random));
            Assert.IsNotNull(mutation);

            return sabpole.With(mutation);
        }

        /// <summary>
        /// The same sabpole with a mutation that adds some connections.
        /// </summary>
        public Phenotype Connect(MutationId id, params (OrganId Source, OrganId Target, float Weight)[] connections)
            => sabpole.With(new TestMutation(id, (_, builder) =>
            {
                foreach (var (source, target, weight) in connections) builder.Connect(source, target, weight);
            })
            {
                Sequence = sabpole.Mutations.NextSequence,
            });

        public ConnectionOrgan? GetConnection(OrganId source, OrganId target) => (ConnectionOrgan?)sabpole.Body.Find(ConnectionOrgan.GetId(source, target));

        /// <summary>
        /// What an effector's signal settles down to, given what some receptors read, by what they were before they were ever split.
        /// </summary>
        public float GetOutput(OrganId effector, params (OrganId Receptor, float Signal)[] inputs)
        {
            var body = sabpole.Body;
            var receptors = body.GetOrgans<IReceptor>().ToDictionary(receptor => receptor.Id);
            var signals = receptors.Values.ToDictionary(receptor => receptor.Id, read);

            for (var step = 0; step < 50; step++)
            {
                signals = receptors.Values.ToDictionary(
                    receptor => receptor.Id,
                    receptor => receptor is not IEffector ? signals[receptor.Id] : float.Tanh(combine(receptor)));
            }

            return signals[effector];

            float read(IReceptor receptor)
                => receptor.Constant is { } constant ? constant
                    : inputs.Where(input => input.Receptor == receptor.Unsplit).Sum(input => input.Signal) * ((receptor as SensorBase)?.Strength.Value ?? 1);

            float combine(IReceptor organ)
            {
                NeuronInput[] into = [.. organ.Children.OfType<ConnectionOrgan>()
                    .Select(connection => new NeuronInput(receptors[connection.Source], signals[connection.Source] * connection.Weight.Value))];

                return organ is NeuronBase neuron ? neuron.Combine(into, TestWorld.Default) : into.Sum(input => input.Signal);
            }
        }
    }
}
