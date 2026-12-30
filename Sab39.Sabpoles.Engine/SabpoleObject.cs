using Sab39.Core.Components;
using Sab39.Sabpoles.Evolution;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A sabpole as an object in the game, for a UI to show. What it's really like is all in <see cref="Sabpole"/>, and this only follows that.
/// </summary>
/// <remarks>
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class SabpoleObject : SabpolesObjectBase
{
    public SabpoleObject(Sabpole sabpole)
    {
        Sabpole = sabpole;
        CatchUp();
    }

    public Sabpole Sabpole { get; }

    /// <summary>
    /// How full of energy it is, only so that it counts as having changed when that does, even if it hasn't moved.
    /// </summary>
    private float energy { get; set => this.SetProperty(ref field, value); }

    /// <summary>
    /// Brings it up to date with the sabpole, at the end of a tick.
    /// </summary>
    internal void CatchUp()
    {
        Position = Sabpole.Position;
        Rotation = Sabpole.Rotation;
        Velocity = Sabpole.Velocity;
        AngularVelocity = Sabpole.AngularVelocity;
        energy = Sabpole.Energy;
    }

    /// <summary>
    /// How many other living sabpoles it isn't genetically compatible with: not more likely than
    /// not to be fertile together. Refreshed now and then rather than kept exact.
    /// </summary>
    public int IncompatibleCount { get; internal set => this.SetProperty(ref field, value); }
}
