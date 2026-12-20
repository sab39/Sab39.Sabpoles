using Sab39.Sabric.Engine.Aether;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Anything that exists in a Sabpoles world.
/// </summary>
public abstract class SabpolesObjectBase : AetherObjectBase
{
    public override SabpolesSpace Space => (SabpolesSpace)base.Space;
}
