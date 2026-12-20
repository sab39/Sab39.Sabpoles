using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Food. Eaten whole by the first sabpole to touch it.
/// </summary>
/// <remarks>
/// Static and a sensor: nothing can push a plant around, and touching one is eating it rather than
/// bumping into it.
///
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class Plant : SabpolesObjectBase
{
    public Plant() => BodyType = BodyType.Static;

    public float Radius => WorldRules.PlantRadius;

    public float Energy => WorldRules.PlantEnergy;

    protected override void InitializeBody() => Body.CreateFixture(new CircleShape(Radius, 1)).IsSensor = true;
}
