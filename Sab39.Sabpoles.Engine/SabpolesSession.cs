using Sab39.Sabric.Engine;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One run of the simulation.
/// </summary>
public sealed class SabpolesSession : GameSessionBase
{
    public override SabpolesSpace CurrentSpace => field ??= new(this);

    protected override void OnInit() => CurrentSpace.Populate();
}
