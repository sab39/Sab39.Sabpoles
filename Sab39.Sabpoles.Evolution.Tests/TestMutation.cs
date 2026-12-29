using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// A mutation that does whatever a test says. It has no type.
/// </summary>
public sealed class TestMutation(MutationId id) : IMutation
{
    public IMutationType Type => throw new NotSupportedException();

    public MutationId Id { get; } = id;

    public float HueShift { get; init; }

    public IReadOnlyList<OrganAddition> Additions { get; init; } = [];

    public IReadOnlyList<OrganRemoval> Removals { get; init; } = [];
}
