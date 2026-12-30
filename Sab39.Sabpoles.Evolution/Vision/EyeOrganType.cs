using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// The type of organ that an <see cref="EyeOrgan"/> is, which looks through all of a sabpole's eyes at once, since they have much the same things in view.
/// </summary>
/// <remarks>
/// Each eye has its own field of view, pointing its own way, and its own range. Everything in view of an eye adds its proximity times its centrality:
/// proximity falling from 1 at the viewer's centre to 0 at that eye's range, and centrality from 1
/// in the middle of its field to 0 at its edge. So something close and dead ahead counts for a lot,
/// and the far edge of the field counts for nothing.
///
/// What its rods and cones each make of that is up to them: see <see cref="SensorBase.GetResponse"/>.
///
/// Size doesn't count. Distances are the short way round the wrapping world.
/// </remarks>
public sealed class EyeOrganType : OrganType<EyeOrgan>, ISensingOrganType
{
    public void Sense(Sabpole sabpole, IReadOnlyList<IOrgan> organs)
    {
        var reach = 0f;
        foreach (EyeOrgan eye in organs)
        {
            foreach (SensorBase sensor in eye.Children) sensor.Seen = 0;
            reach = float.Max(reach, eye.Range.Value);
        }

        foreach (var square in sabpole.World.Grid.Near(sabpole.Position, reach))
        {
            foreach (var plant in square.Plants) See(sabpole, plant, organs, reach);

            foreach (var thing in square.Things)
            {
                if (thing != sabpole) See(sabpole, thing, organs, reach);
            }
        }
    }

    private static void See(Sabpole viewer, IThing thing, IReadOnlyList<IOrgan> eyes, float reach)
    {
        var offset = Torus.Offset(viewer.Position, thing.Position);
        var distance = offset.Length();
        if (distance >= reach) return;

        // Negative angles are to the left, since positive is clockwise on screen.
        var angle = float.RadiansToDegrees(float.Atan2(offset.Y, offset.X) - viewer.Rotation);

        foreach (EyeOrgan eye in eyes)
        {
            if (distance >= eye.Range.Value) continue;

            var centrality = GetCentrality(float.Abs(Hues.GetOffset(eye.Direction.Value, angle)), eye.FieldOfView.Value);
            if (centrality <= 0) continue;

            var seen = (1 - (distance / eye.Range.Value)) * centrality;
            foreach (SensorBase sensor in eye.Children) sensor.Seen += sensor.GetResponse(seen, thing);
        }
    }

    /// <summary>
    /// How near the middle of an eye's field something is, from 1 in the middle to 0 at the edge
    /// and beyond, given how far off the middle it is and how wide the field is, both in degrees.
    /// </summary>
    private static float GetCentrality(float offMiddle, float fieldOfView) => float.Max(0, 1 - (offMiddle / (fieldOfView / 2)));

    // What eyes cost.

    /// <summary>
    /// How much a sabpole's eyes cost it, as a multiple of what one eye would: each counts for
    /// <see cref="VisionSettings.EyeCostGrowth"/> times as much as the one before.
    /// </summary>
    private static float GetBurden(OrganCostContext context) => context.CountMultiplying(context.World.Get<VisionSettings>().EyeCostGrowth);

    public override OrganUpkeep GetUpkeep(OrganCostContext context)
        => new(context.World.Get<BodySettings>().RestingCostPerArea * context.World.Get<VisionSettings>().EyeUpkeep * GetBurden(context));

    /// <summary>
    /// How many rods and cones there are, each counting for more the more eyes there are.
    /// </summary>
    /// <remarks>
    /// What the eyes cost is shared out evenly, so that it doesn't matter which came first.
    /// </remarks>
    public override float GetComplexity(OrganCostContext context)
        => context.Organs.Sum(eye => eye.Children.Count) * GetBurden(context) / context.Organs.Count;
}
