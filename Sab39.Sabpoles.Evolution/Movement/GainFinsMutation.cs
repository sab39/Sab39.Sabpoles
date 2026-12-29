using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains <see cref="FinsOrgan"/>, as weak as fins can be.
/// </summary>
[Mutation]
public sealed class GainFinsMutation(MutationId id) : IMutation<GainFinsMutation>
{
    public static string Name => "gain fins";

    public static GainFinsMutation? Create(MutationContext context) => context.Existing.HasOrgan(FinsOrgan.UniqueId) ? null : new(context.Id);

    public MutationId Id { get; } = id;

    public IReadOnlyList<OrganAddition> Additions { get; } = [OrganAddition.Of<FinsOrgan>(FinsOrgan.UniqueId)];
}
