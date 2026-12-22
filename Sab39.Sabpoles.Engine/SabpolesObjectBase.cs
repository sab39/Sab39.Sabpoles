using Sab39.Sabric.Engine;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Anything that exists in a Sabpoles world as an object: sabpoles, for now. Plants are only data in
/// the grid.
/// </summary>
public abstract class SabpolesObjectBase : GameObjectBase
{
    public override SabpolesSpace Space => (SabpolesSpace)base.Space;
}
