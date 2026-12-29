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
public sealed class GainEyeMutation(MutationContext<SabpoleBody> context, NewConnection connection)
    : MutationBase<SabpoleBody>(context), IMutation<GainEyeMutation>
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
        => NewConnection.Pick(context.Sabpole.Body, context.Random) is { } connection ? new(context.For<SabpoleBody>(), connection) : null;

    private readonly NewConnection connection = connection;

    private readonly float direction = (context.Random.NextSingle() < 0.5f ? 1 : -1) * float.Pow(context.Random.NextSingle(), DirectionFocus) * 180;

    /// <summary>
    /// What cone it has, or null for one with rods.
    /// </summary>
    private readonly NewCone? cone = context.Random.NextSingle() < RodsChance ? null : NewCone.Pick(context.Sabpole.Mutations.Hue, context.Random);

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var eye = builder.AddOrgan<EyeOrgan>(
            Id.GetOrganId(),
            body,
            (nameof(EyeOrgan.Direction), new(this.direction)),
            (nameof(EyeOrgan.FieldOfView), new(StartingFieldOfView)),
            (nameof(EyeOrgan.Range), new(StartingRange)));

        SensorBase sensor = this.cone is null ? RodsOrgan.AddTo(eye, builder) : ConeOrgan.AddTo(eye, Id.GetOrganId("cone"), this.cone, builder);
        builder.Connect(sensor.Id, this.connection.Target, this.connection.Weight);
    }
}
