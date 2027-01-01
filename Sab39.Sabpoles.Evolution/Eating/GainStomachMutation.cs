using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// Gains a small <see cref="StomachOrgan"/>, with a <see cref="StomachReceptor"/> that comes with some <see cref="BlankWires"/>.
/// </summary>
[Mutation]
public sealed class GainStomachMutation(MutationOrigin origin, BlankWires wires) : MutationBase<SabpoleBody>(origin), IMutation<GainStomachMutation>
{
    public static string Name => "gain a stomach";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainStomachMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(StomachOrgan.UniqueId) is null ? new(context.CreateOrigin(), BlankWires.PickFrom(context)) : null;

    /// <summary>
    /// The blank connections from its <see cref="StomachReceptor"/>.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    /// <summary>
    /// Nothing without a stomach that works, so one that's dormant or lost makes no difference.
    /// </summary>
    public override float GetDistanceIn(Phenotype sabpole) => sabpole.Body.Stomach is null ? 0 : Distance;

    private const float StartingSize = 0.3f;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var stomach = builder.AddOrgan<StomachOrgan>(
            StomachOrgan.UniqueId,
            body,
            (nameof(StomachOrgan.Size), new(StartingSize)),
            (nameof(StomachOrgan.MeatEatingEfficiency), new(1)),
            (nameof(StomachOrgan.DigestionSpeed), new(1)));
        builder.AddOrgan<StomachReceptor>(StomachReceptor.UniqueId, stomach);
        Wires.Connect(StomachReceptor.UniqueId, builder);
    }
}