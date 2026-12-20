using Sab39.Sabric.Engine;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One run of the simulation, from a seed: two runs with the same seed, ticked the same way, come
/// out exactly the same.
/// </summary>
public sealed class SabpolesSession(int seed) : GameSessionBase
{
    /// <summary>
    /// A run from a seed picked at random.
    /// </summary>
    public SabpolesSession()
        : this(Random.Shared.Next())
    {
    }

    public int Seed { get; } = seed;

    public override SabpolesSpace CurrentSpace => field ??= new(this);

    protected override void OnInit()
    {
        Randomness.Seed(Seed);
        CurrentSpace.Populate();
    }
}
