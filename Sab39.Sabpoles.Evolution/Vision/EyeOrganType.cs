using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// The type of organ that an <see cref="EyeOrgan"/> is, which looks through each of a sabpole's eyes just before its brain steps.
/// </summary>
/// <remarks>
/// Each eye has its own field of view, pointing its own way, and its own range. Everything in view of an eye adds how big it looks times its centrality:
/// how big it looks being its radius over how far away its middle is, up to 1, which goes by the angle it takes up, and centrality falling from 1
/// in the middle of its field to 0 at its edge. So something big, close and dead ahead counts for a lot,
/// and the far edge of the field counts for nothing.
///
/// What its rods and cones each make of that is up to them: see <see cref="SensorBase.GetResponse"/>.
///
/// The way to everything it sees is averaged too, by how strongly all its rods and cones between them respond to each thing.
///
/// Bare trunks look smaller than they are: see <see cref="WorldRules.TrunkApparentSize"/>. Distances are the short way round the wrapping world.
/// </remarks>
public sealed class EyeOrganType : OrganType<EyeOrgan>, ISensingOrganType
{
    public void Sense(Sabpole sabpole, IReadOnlyList<IOrgan> organs)
    {
        // Counting rather than using foreach, which would allocate something each time for going through an interface.
        for (var i = 0; i < organs.Count; i++) Look(sabpole, (EyeOrgan)organs[i]);
    }

    private static void Look(Sabpole sabpole, EyeOrgan eye)
    {
        foreach (var sensor in eye.Sensors) sensor.Seen = 0;
        eye.Source = Vector2.Zero;

        var grid = sabpole.World.Grid;
        var (position, range) = (sabpole.Position, eye.Range.Value);
        Sector view = new(sabpole.Rotation + float.DegreesToRadians(eye.Direction.Value), float.DegreesToRadians(eye.FieldOfView.Value / 2), range);

        foreach (var (plant, offset) in grid.PlantsNear(position, range, view))
        {
            See(sabpole, eye, view, plant, offset, plant.IsBare ? plant.TrunkRadius * sabpole.World.Rules.TrunkApparentSize : plant.Radius);
        }

        if (grid.CorpseCount > 0)
        {
            foreach (var (corpse, offset) in grid.CorpsesNear(position, range, view)) See(sabpole, eye, view, corpse, offset, corpse.Radius);
        }

        foreach (var thing in grid.ThingsNear(position, range, view))
        {
            if (thing != sabpole) See(sabpole, eye, view, thing, Torus.Offset(position, thing.Position), thing.Radius);
        }
    }

    private static void See(Sabpole viewer, EyeOrgan eye, in Sector view, IThing thing, Vector2 offset, float radius)
    {
        if (radius <= 0) return;

        // Most of what's near isn't in view, so that's ruled out before working out any angles.
        var distance = offset.Length();
        if (distance >= eye.Range.Value || !view.MightContain(offset, distance)) return;

        // Negative angles are to the left, since positive is clockwise on screen.
        var angle = float.RadiansToDegrees(float.Atan2(offset.Y, offset.X) - viewer.Rotation);
        var centrality = GetCentrality(float.Abs(Hues.GetOffset(eye.Direction.Value, angle)), eye.FieldOfView.Value);
        if (centrality <= 0) return;

        // All there is to see, if the eye's inside it.
        var size = radius / float.Max(distance, radius);
        var seen = size * centrality;

        var total = 0f;
        foreach (var sensor in eye.Sensors)
        {
            var response = sensor.GetResponse(seen, thing);
            sensor.Seen += response;
            total += response;
        }

        if (distance > 0) eye.Source += offset * (total / distance);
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
        => context.Organs.Sum(eye => eye.Children.OfType<SensorBase>().Count()) * GetBurden(context) / context.Organs.Count;
}
