using Sab39.Sabric.UI.BlazorSVG;
using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// One run of the simulation: the session, the loop that ticks it, and the SVG it draws into.
/// </summary>
public sealed partial class SabpolesUI : GameUIBase<SabpolesSession>
{
    // The world decides how much there is to see, rather than the two of them agreeing separately.
    public float ViewWidth => SabpolesSpace.WorldSize.X;
    public float ViewHeight => SabpolesSpace.WorldSize.Y;

    protected override SabpolesSession CreateSession() => new();

    /// <remarks>
    /// A simulation has no game over: it runs for as long as it is on screen.
    /// </remarks>
    protected override bool IsGameOver => false;

    protected override void NotifyGameOver() { }
}
