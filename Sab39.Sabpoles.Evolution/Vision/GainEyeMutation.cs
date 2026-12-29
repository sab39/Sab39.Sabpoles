using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Gains an <see cref="EyeOrgan"/>, with rods or a cone and a weak connection from that to somewhere.
/// </summary>
/// <remarks>
/// It can look any way, but the nearer to straight ahead the likelier.
/// </remarks>
[Mutation]
public sealed class GainEyeMutation(MutationOrigin origin, float direction, NewCone? cone, NewConnection connection)
    : MutationBase<SabpoleBody>(origin), IMutation<GainEyeMutation>
{
    private const float StartingFieldOfView = 90;
    private const float StartingRange = 40;

    /// <summary>
    /// How closely it keeps to looking straight ahead. At 3, half are within 23 degrees.
    /// </summary>
    private const float DirectionFocus = 3;

    private const float RodsChance = 1f / 3;

    public static string Name => "gain an eye";

    public static float Likelihood => 0.02f;

    public static float GetLikelihoodFactor(MutationContext context) => EyeRarity.GetFactor(context);

    public static GainEyeMutation? Create(MutationContext context)
    {
        var random = context.Random;
        if (NewConnection.Pick(context.Sabpole.Body, random) is not { } connection) return null;

        var side = random.NextSingle() < 0.5f ? 1 : -1;
        var direction = side * float.Pow(random.NextSingle(), DirectionFocus) * 180;
        var cone = random.NextSingle() < RodsChance ? null : NewCone.Pick(context.Sabpole.Mutations.Hue, random);

        return new(context.CreateOrigin(), direction, cone, connection);
    }

    /// <summary>
    /// Which way the eye starts out looking, in degrees off straight ahead.
    /// </summary>
    public float Direction { get; } = direction;

    /// <summary>
    /// What cone it has, or null for one with rods.
    /// </summary>
    public NewCone? Cone { get; } = cone;

    public NewConnection Connection { get; } = connection;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var eye = builder.AddOrgan<EyeOrgan>(
            Id.GetOrganId(),
            body,
            (nameof(EyeOrgan.Direction), new(Direction)),
            (nameof(EyeOrgan.FieldOfView), new(StartingFieldOfView)),
            (nameof(EyeOrgan.Range), new(StartingRange)));

        SensorBase sensor = Cone is null ? RodsOrgan.AddTo(eye, builder) : ConeOrgan.AddTo(eye, Id.GetOrganId("cone"), Cone, builder);
        builder.Connect(sensor.Id, Connection.Target, Connection.Weight);
    }
}
