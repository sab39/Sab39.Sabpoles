using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// Gains a <see cref="StomachOrgan"/>, with a <see cref="StomachReceptor"/> that comes with some <see cref="BlankWires"/>, and <see cref="FinsOrgan"/> too if it hasn't got any.
/// </summary>
/// <remarks>
/// So that there's never a time when carnivores without fins are chasing herbivores that have them. Each can still be lost without the other, and a stomach works as well as ever without fins.
/// </remarks>
[Mutation]
public sealed class GainStomachMutation(MutationOrigin origin, BlankWires wires, BlankWires? finWires = null) : MutationBase<SabpoleBody>(origin), IMutation<GainStomachMutation>
{
    public static string Name => "gain a stomach";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainStomachMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(StomachOrgan.UniqueId) is null
            ? new(context.CreateOrigin(), BlankWires.PickFrom(context), BlankWires.PickInto(context, ThrustEffector.UniqueId))
            : null;

    /// <summary>
    /// The blank connections from its <see cref="StomachReceptor"/>.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    /// <summary>
    /// The blank connections to thrust, which are none if it had that already, or null if this doesn't bring fins at all, as those from before it did don't.
    /// </summary>
    public BlankWires? FinWires { get; } = finWires;

    /// <summary>
    /// Nothing, since how big a stomach is counts by itself, whichever mutation it came from: see <see cref="MeatSettings.StomachSizeDistance"/>. Otherwise those that got theirs from different ones
    /// would count as different for having the same thing, and could hardly breed with each other. One that's dormant or lost makes no difference at all.
    /// </summary>
    public override float GetDistanceIn(Phenotype sabpole) => 0;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var stomach = builder.AddOrgan<StomachOrgan>(
            StomachOrgan.UniqueId,
            body,
            (nameof(StomachOrgan.Size), new(builder.World.Get<MeatSettings>().NewStomachSize)),
            (nameof(StomachOrgan.MeatEatingEfficiency), new(1)),
            (nameof(StomachOrgan.DigestionSpeed), new(1)));
        builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, stomach);
        Wires.Connect(StomachReceptor.UniqueId, builder);

        if (FinWires is null) return;

        // The same as gaining fins by themselves. If there are some already, these are the same ones.
        builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(FinsOrgan.Weakest)));
        builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
        FinWires.Connect(ThrustEffector.UniqueId, builder);
    }
}