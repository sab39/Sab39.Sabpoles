using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains <see cref="RodsOrgan"/> in an eye without any, with some <see cref="BlankWires"/>.
/// </summary>
[Mutation]
public sealed class GainRodsMutation(MutationOrigin origin, BlankWires wires) : MutationBase<EyeOrgan>(origin), IMutation<GainRodsMutation>
{
    public static string Name => "gain rods";

    public static float Likelihood => 0.04f / 3;

    public static float DistanceWeight => 1.5f;

    public static GainRodsMutation? Create(MutationContext context)
        => context.Sabpole.Body.Find(RodsOrgan.GetId(context.Organ.Id)) is null ? new(context.CreateOrigin(), BlankWires.PickFrom(context)) : null;

    /// <summary>
    /// The blank connections it comes with.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
        => Wires.Connect(RodsOrgan.AddTo(eye, builder).Id, builder);
}
