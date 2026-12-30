using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// A mutation that does whatever a test says, to the body unless it says otherwise.
/// </summary>
public sealed class TestMutation(MutationId id, Action<IOrgan, BodyBuilder>? apply = null) : IMutation
{
    private readonly Action<IOrgan, BodyBuilder>? apply = apply;

    public IMutationType Type { get; } = new TestMutationType(_ => null);

    public MutationId Id { get; } = id;

    public float HueShift { get; init; }

    public float DistanceFactor { get; init; } = 1;

    public int Sequence { get; init; }

    public OrganId OrganId { get; init; } = SabpoleBody.UniqueId;

    public void ApplyTo(IOrgan organ, BodyBuilder builder) => this.apply?.Invoke(organ, builder);

    /// <summary>
    /// Adds a <see cref="TestOrgan"/> to the body.
    /// </summary>
    public static TestMutation Adding(MutationId id, OrganId organ, int sequence = 0) => Adding(id, organ, SabpoleBody.UniqueId, sequence);

    /// <summary>
    /// Adds a <see cref="TestOrgan"/> to another organ.
    /// </summary>
    public static TestMutation Adding(MutationId id, OrganId organ, OrganId parent, int sequence = 0)
        => new(id, (parent, builder) => builder.AddOrgan<TestOrgan>(organ, parent)) { OrganId = parent, Sequence = sequence };

    /// <summary>
    /// Adds a <see cref="TestGeneOrgan"/>, with every gene starting at the same value.
    /// </summary>
    public static TestMutation AddingGenes(MutationId id, OrganId organ, OrganId parent, float value, int sequence = 0)
        => new(id, (parent, builder) => TestGeneOrgan.Add(builder, organ, parent, value)) { OrganId = parent, Sequence = sequence };

    /// <summary>
    /// Undoes what some mutations did to add an organ.
    /// </summary>
    public static TestMutation Removing(MutationId id, OrganId organ, IReadOnlyCollection<MutationId> undone, int sequence = 0)
        => new(id, (organ, builder) => builder.RemoveOrgan(organ, undone)) { OrganId = organ, Sequence = sequence };
}
