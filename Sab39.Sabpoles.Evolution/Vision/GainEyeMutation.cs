using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains an <see cref="EyeOrgan"/>, with rods or a cone. Those and its <see cref="EyeDirectionReceptor"/> each come with some <see cref="BlankWires"/>.
/// </summary>
/// <remarks>
/// It can look any way, but the nearer to straight ahead the likelier.
/// </remarks>
[Mutation]
public sealed class GainEyeMutation(MutationOrigin origin, float direction, NewCone? cone, BlankWires wires, BlankWires directionWires)
    : MutationBase<SabpoleBody>(origin), IMutation<GainEyeMutation>
{
    public static string Name => "gain an eye";

    public static float Likelihood => 0.02f;

    public static float DistanceWeight => 3;

    public static float HueShiftScale => 3;

    public static float GetLikelihoodFactor(MutationContext context) => EyeRarity.GetFactor(context);

    public static GainEyeMutation? Create(MutationContext context)
    {
        var random = context.Random;
        var rules = context.World.Get<VisionSettings>();

        var side = random.NextSingle() < 0.5f ? 1 : -1;
        var direction = side * float.Pow(random.NextSingle(), rules.NewEyeFocus) * 180;
        var cone = random.NextSingle() < rules.NewSensorRodsChance ? null : NewCone.Pick(context.World, context.Sabpole.Mutations.Hue, random);

        return new(context.CreateOrigin(), direction, cone, BlankWires.PickFrom(context), BlankWires.PickFrom(context));
    }

    /// <summary>
    /// Which way the eye starts out looking, in degrees off straight ahead.
    /// </summary>
    public float Direction { get; } = direction;

    /// <summary>
    /// What cone it has, or null for one with rods.
    /// </summary>
    public NewCone? Cone { get; } = cone;

    /// <summary>
    /// The blank connections from its rods or cone.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    /// <summary>
    /// The blank connections from its <see cref="EyeDirectionReceptor"/>.
    /// </summary>
    public BlankWires DirectionWires { get; } = directionWires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var settings = builder.World.Get<VisionSettings>();
        var eye = builder.AddOrgan<EyeOrgan>(
            Id.GetOrganId(),
            body,
            settings.GetStartingGene(nameof(EyeOrgan.Direction), _ => Direction),
            settings.GetStartingGene(nameof(EyeOrgan.FieldOfView), rules => rules.NewEyeFieldOfView),
            settings.GetStartingGene(nameof(EyeOrgan.Range), rules => rules.NewEyeRange));

        SensorBase sensor = Cone is null ? RodsOrgan.AddTo(eye, builder) : ConeOrgan.AddTo(eye, Id.GetOrganId("cone"), Cone, builder);
        Wires.Connect(sensor.Id, builder);
        DirectionWires.Connect(EyeDirectionReceptor.AddTo(eye, builder).Id, builder);
    }
}
