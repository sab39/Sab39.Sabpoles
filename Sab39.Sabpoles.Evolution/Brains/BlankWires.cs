using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Connections that something new gets besides what makes it work, to and from random places. Their weights are zero, so they do nothing until learning finds a use for them.
/// </summary>
/// <remarks>
/// They stay at exactly zero from one generation to the next, and are likelier to be lost than others, unless somebody learns enough for one to be worth passing on: see
/// <see cref="ConnectionOrgan.IsBlank"/>.
/// </remarks>
/// <param name="Sources">Where those into it come from.</param>
/// <param name="Targets">Where those out of it go.</param>
public sealed record BlankWires(ImmutableArray<OrganId> Sources, ImmutableArray<OrganId> Targets)
{
    /// <summary>
    /// Picks some for a new receptor, which is what an eye sees by.
    /// </summary>
    /// <param name="context">What there is to go on.</param>
    /// <param name="connected">Where it's connected to already.</param>
    public static BlankWires PickFrom(MutationContext context, OrganId connected)
        => new([], PickTargets(context, context.World.Get<BrainSettings>().BlankConnections, connected));

    /// <summary>
    /// Picks some for an effector that might be new.
    /// </summary>
    /// <param name="context">What there is to go on.</param>
    /// <param name="effector">The effector.</param>
    /// <param name="connected">What's connected to it already, or is about to be.</param>
    public static BlankWires PickInto(MutationContext context, OrganId effector, OrganId connected)
        => new(PickSources(context, context.World.Get<BrainSettings>().BlankConnections, connected, effector), []);

    /// <summary>
    /// Picks some into and out of a new neuron that's forming on a connection.
    /// </summary>
    /// <param name="context">What there is to go on.</param>
    /// <param name="noticesZero">Whether even a weight of zero would change what the neuron does, so that it can't have any into it.</param>
    public static BlankWires PickFor(MutationContext context, bool noticesZero = false)
    {
        var count = context.World.Get<BrainSettings>().NeuronBlankConnections;
        var connection = (ConnectionOrgan)context.Organ;
        return new(noticesZero ? [] : PickSources(context, count, connection.Source), PickTargets(context, count, connection.Target));
    }

    private static ImmutableArray<OrganId> PickSources(MutationContext context, int count, OrganId connected, OrganId? target = null)
        => Pick(
            [
                .. from receptor in context.Sabpole.Body.GetOrgans<IReceptor>()
                   where !receptor.IsUseless && receptor.Constant != 0 && receptor.Id != connected
                   where target is not { } effector || context.Sabpole.Body.Find(ConnectionOrgan.GetId(receptor.Id, effector)) is null
                   select receptor.Id,
            ],
            count,
            context.Random);

    private static ImmutableArray<OrganId> PickTargets(MutationContext context, int count, OrganId connected)
        => Pick(
            [
                .. from effector in context.Sabpole.Body.GetOrgans<IEffector>()
                   where !effector.IsUseless && !effector.NoticesZero && effector.Id != connected
                   select effector.Id,
            ],
            count,
            context.Random);

    private static ImmutableArray<OrganId> Pick(List<OrganId> from, int count, Random random)
    {
        var picked = ImmutableArray.CreateBuilder<OrganId>();
        while (picked.Count < count && from.Count > 0)
        {
            var index = random.Next(from.Count);
            picked.Add(from[index]);
            from.RemoveAt(index);
        }

        return picked.ToImmutable();
    }

    /// <summary>
    /// Connects them all.
    /// </summary>
    public void Connect(OrganId organ, BodyBuilder builder)
    {
        var plasticity = builder.World.Get<BrainSettings>().BlankPlasticity;
        foreach (var source in Sources) builder.Connect(source, organ, 0, plasticity);
        foreach (var target in Targets) builder.Connect(organ, target, 0, plasticity);
    }
}