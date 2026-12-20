using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One creature.
/// </summary>
/// <remarks>
/// Round as far as the physics is concerned; the tadpole shape is only in how it is drawn, until
/// something collides and the shape starts to matter.
///
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class Sabpole : SabpolesObjectBase
{
    /// <remarks>
    /// The shape exists from construction rather than being built on attach, so a detached sabpole
    /// still has a size.
    /// </remarks>
    public CircleShape Circle { get; } = new(3, 1);

    public float Radius { get => Circle.Radius; set => Circle.Radius = value; }

    /// <summary>
    /// Its colour, as a hue in degrees.
    /// </summary>
    /// <remarks>
    /// Just a hue, with saturation and lightness left to the view, because nothing yet says what a
    /// sabpole's colour is made of - that is a question for when it becomes a gene and something can
    /// see it.
    /// </remarks>
    public float Hue { get; init; }

    protected override void InitializeBody()
    {
        // Nothing slows it and nothing puts it to sleep: it swims at whatever speed it was given.
        Body.LinearDamping = 0;
        Body.AngularDamping = 0;
        Body.SleepingAllowed = false;

        // A body with a shape, ready for when sabpoles do collide, but colliding with nothing yet.
        Body.CreateFixture(Circle).CollidesWith = Category.None;
    }
}
