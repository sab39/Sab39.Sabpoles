using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Loses an eye's rods.
/// </summary>
[Mutation]
public sealed class LoseRodsMutation(MutationContext<RodsOrgan> context) : LoseSensorMutationBase<RodsOrgan>(context), IMutation<LoseRodsMutation>
{
    public static string Name => "lose rods";

    public static float Likelihood => 0.01f;

    public static LoseRodsMutation? Create(MutationContext context) => new(context.For<RodsOrgan>());
}
