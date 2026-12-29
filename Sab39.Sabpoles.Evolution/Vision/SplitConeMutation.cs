using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Splits a cone in two, each half as strong, so that between them they do what it did.
/// </summary>
[Mutation]
public sealed class SplitConeMutation(MutationContext<ConeOrgan> context) : MutationBase<ConeOrgan>(context), IMutation<SplitConeMutation>
{
    public static string Name => "split a cone";

    public static float Likelihood => 0.01f;

    public static SplitConeMutation? Create(MutationContext context) => new(context.For<ConeOrgan>());

    private readonly ImmutableArray<MutationId> undone = context.Sabpole.Body.GetAddedBy(context.Organ.Id);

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
        builder.RemoveOrgan(cone, this.undone);
    }
}
