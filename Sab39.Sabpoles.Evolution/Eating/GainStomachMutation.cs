using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// Gains a <see cref="StomachOrgan"/>, with a <see cref="StomachReceptor"/> that comes with some <see cref="BlankWires"/>.
/// </summary>
/// <remarks>
/// It only ever happens to one with <see cref="FinsOrgan"/>, so that carnivores don't come about before there's anything that can swim, and then die out chasing it. But a stomach works as well as ever without them, if they're lost later or a child only inherits the stomach.
/// </remarks>
[Mutation]
public sealed class GainStomachMutation(MutationOrigin origin, BlankWires wires) : MutationBase<SabpoleBody>(origin), IMutation<GainStomachMutation>
{
    public static string Name => "gain a stomach";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainStomachMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(StomachOrgan.UniqueId) is null && context.Sabpole.Body.Find(FinsOrgan.UniqueId) is not null
            ? new(context.CreateOrigin(), BlankWires.PickFrom(context))
            : null;

    /// <summary>
    /// The blank connections from its <see cref="StomachReceptor"/>.
    /// </summary>
    public BlankWires Wires { get; } = wires;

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
    }
}