using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Loses a neuron, by undoing whatever way it came about.
/// </summary>
/// <remarks>
/// If it's half of one that split, and there's anything left of the other half, they're made one again. Otherwise the connection it formed on comes
/// back, if both ends of it are still there, doing much what the neuron did.
/// </remarks>
[Mutation]
public sealed class LoseNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<NeuronBase>(origin), IMutation<LoseNeuronMutation>, IUndoingMutation
{
    public static string Name => "lose a neuron";

    public static float Likelihood => 0.005f;

    public static LoseNeuronMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(NeuronBase neuron, BodyBuilder builder)
    {
        if (neuron.Lineage.IsHalf)
        {
            List<NeuronBase> parts = [.. builder.Body.GetOrgans<NeuronBase>().Where(other => other.Lineage.IsSplitFrom(neuron.Lineage.Whole))];
            if (parts.Count > 1)
            {
                Merge(neuron, parts, builder);
                return;
            }
        }

        Restore(neuron, builder);
        builder.RemoveOrgan(neuron, Undone);
    }

    /// <summary>
    /// Makes everything that split from the same neuron one again. What goes into it is the average of what went into each, and what comes out is
    /// what they passed on between them.
    /// </summary>
    private void Merge(NeuronBase neuron, IReadOnlyList<NeuronBase> parts, BodyBuilder builder)
    {
        var merged = builder.AddCopy(neuron, Id.GetOrganId(), neuron.Parent);
        merged.Lineage = neuron.Lineage.Whole;
        merged.FormedOn = neuron.FormedOn;

        // A half that's split again counts for as much as one that hasn't.
        var shares = parts.ToDictionary(part => part.Id, part => float.Exp2(-part.Lineage.Path.Length));
        var total = shares.Values.Sum();

        OrganId replace(OrganId id) => shares.ContainsKey(id) ? merged.Id : id;

        var connections = from connection in builder.Body.GetOrgans<ConnectionOrgan>()
                          where shares.ContainsKey(connection.Source) || shares.ContainsKey(connection.Target)
                          group connection by (Source: replace(connection.Source), Target: replace(connection.Target));

        foreach (var same in connections.ToList())
        {
            var weight = same.Sum(connection => connection.Weight.Value * (shares.TryGetValue(connection.Target, out var share) ? share / total : 1));
            builder.Connect(same.Key.Source, same.Key.Target, weight, same.Average(connection => connection.Plasticity.Value));
        }

        foreach (var part in parts) builder.RemoveOrgan(part, builder.GetAddedBy(part.Id));
    }

    /// <summary>
    /// Brings back the connection that a neuron replaced.
    /// </summary>
    private static void Restore(NeuronBase neuron, BodyBuilder builder)
    {
        // One of these left the connection where it was.
        if (neuron.FormsBeside || neuron.FormedOn is not var (source, target, _)) return;

        if (find(source, target) is null && find(source, neuron.Id) is { } into && find(neuron.Id, target) is { } outOf)
        {
            builder.Connect(source, target, into.Weight.Value * outOf.Weight.Value);
        }

        ConnectionOrgan? find(OrganId from, OrganId to) => builder.Body.Find(ConnectionOrgan.GetId(from, to)) as ConnectionOrgan;
    }
}
