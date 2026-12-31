using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Splits an eye in two, each just like it but with rods and cones half as strong, so that between them they do what it did.
/// </summary>
/// <remarks>
/// Both still see everything the same way off, so it's the connections from their <see cref="EyeDirectionReceptor"/>s that are half as strong.
/// </remarks>
[Mutation]
public sealed class SplitEyeMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<EyeOrgan>(origin), IMutation<SplitEyeMutation>, IUndoingMutation
{
    public static string Name => "split an eye";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 0.5f;

    public static float GetLikelihoodFactor(MutationContext context) => EyeRarity.GetFactor(context);

    public static SplitEyeMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(EyeOrgan eye, BodyBuilder builder)
    {
        var direction = eye.GetOrgan<EyeDirectionReceptor>();
        List<SensorBase> sensors = [.. eye.GetOrgans<SensorBase>()];
        OrganId[] halves = [Id.GetOrganId("a"), Id.GetOrganId("b")];

        foreach (var id in halves)
        {
            var half = builder.AddCopy(eye, id, eye.Parent);
            foreach (var sensor in sensors)
            {
                var copy = builder.AddCopy(sensor, getId(sensor, id), half, (nameof(SensorBase.Strength), 0.5f));
                copy.Unsplit = sensor.Unsplit;
            }

            if (direction is not null) EyeDirectionReceptor.AddTo(half, builder).Unsplit = direction.Unsplit;
        }

        var replacements = sensors.ToDictionary(sensor => sensor.Id, sensor => halves.Select(half => getId(sensor, half)).ToArray());
        if (direction is not null) replacements.Add(direction.Id, [.. halves.Select(EyeDirectionReceptor.GetId)]);

        builder.CopyConnections(replacements, connection => connection.Source == direction?.Id ? 0.5f : 1);
        builder.RemoveOrgan(eye, Undone);

        static OrganId getId(SensorBase sensor, OrganId half) => sensor is RodsOrgan ? RodsOrgan.GetId(half) : $"{half}/{sensor.Id}";
    }
}
