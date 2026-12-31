using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains a <see cref="ConeOrgan"/> in an eye, with some <see cref="BlankWires"/>.
/// </summary>
[Mutation]
public sealed class GainConeMutation(MutationOrigin origin, NewCone cone, BlankWires wires) : MutationBase<EyeOrgan>(origin), IMutation<GainConeMutation>
{
    public static string Name => "gain a cone";

    public static float Likelihood => 0.04f * 2 / 3;

    public static float DistanceWeight => 1.5f;

    public static GainConeMutation? Create(MutationContext context)
        => new(context.CreateOrigin(), NewCone.Pick(context.World, context.Sabpole.Mutations.Hue, context.Random), BlankWires.PickFrom(context));

    public NewCone Cone { get; } = cone;

    /// <summary>
    /// The blank connections it comes with.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => Wires.Connect(ConeOrgan.AddTo(eye, Id.GetOrganId(), Cone, builder).Id, builder);
}
