using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Splits a neuron in two, which between them do exactly what it did.
/// </summary>
/// <remarks>
/// Everything that went into it goes into each half, and each passes on half of what it did to the same places, itself and its other half included.
/// </remarks>
[Mutation]
public sealed class SplitNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<NeuronBase>(origin), IMutation<SplitNeuronMutation>, IUndoingMutation
{
    public static string Name => "split a neuron";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 0.5f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    public static SplitNeuronMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(NeuronBase neuron, BodyBuilder builder)
    {
        OrganId[] halves = [Id.GetOrganId("a"), Id.GetOrganId("b")];
        foreach (var (id, lineage) in halves.Zip([neuron.Lineage.First, neuron.Lineage.Second]))
        {
            var half = builder.AddCopy(neuron, id, neuron.Parent);
            half.Lineage = lineage;
            half.FormedOn = neuron.FormedOn;
        }

        Dictionary<OrganId, OrganId[]> replacements = new() { [neuron.Id] = halves };
        builder.CopyConnections(replacements, connection => connection.Source == neuron.Id ? 0.5f : 1);
        builder.RemoveOrgan(neuron, Undone);
    }
}
