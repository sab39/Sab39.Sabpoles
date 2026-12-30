using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Splits a cone in two, each half as strong, so that between them they do what it did.
/// </summary>
[Mutation]
public sealed class SplitConeMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConeOrgan>(origin), IMutation<SplitConeMutation>, IUndoingMutation
{
    public static string Name => "split a cone";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 0.5f;

    public static SplitConeMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConeOrgan cone, BodyBuilder builder)
    {
        OrganId[] halves = [Id.GetOrganId("a"), Id.GetOrganId("b")];
        foreach (var id in halves)
        {
            var half = builder.AddCopy(cone, id, cone.Parent, (nameof(SensorBase.Strength), 0.5f));
            half.Unsplit = cone.Unsplit;
        }

        Dictionary<OrganId, OrganId[]> replacements = new() { [cone.Id] = halves };
        builder.CopyConnections(replacements, _ => 1);
        builder.RemoveOrgan(cone, Undone);
    }
}
