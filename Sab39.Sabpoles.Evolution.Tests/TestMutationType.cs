using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// A type of mutation that does whatever a test says when it gets a chance.
/// </summary>
public sealed class TestMutationType(Func<MutationContext, IMutation?> getMutation) : IMutationType
{
    private readonly Func<MutationContext, IMutation?> getMutation = getMutation;

    public string Identifier => "Test";

    public string Name => "test";

    public Type MutationClass => typeof(TestMutation);

    public IMutation? GetMutationFor(MutationContext context) => this.getMutation(context);
}
