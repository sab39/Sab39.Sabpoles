using System.Numerics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a sabpole's eyes see: one number for each eye's rods and one for each of its cones, for how
/// much there is in view.
/// </summary>
/// <remarks>
/// Each eye has its own field of view, pointing its own way, and its own range: see
/// <see cref="EyeGenes"/>. Everything in view of an eye adds its proximity times its centrality:
/// proximity falling from 1 at the viewer's centre to 0 at that eye's range, and centrality from 1
/// in the middle of its field to 0 at its edge. So something close and dead ahead counts for a lot,
/// and the far edge of the field counts for nothing.
///
/// That is then scaled by how sensitive the rods or cone are to it. Rods see anything at all, whatever its
/// colour. A cone sees what's near its hue, falling off as a Gaussian as wide as its hue
/// width, and only as much as its colour is saturated, so a starving sabpole or a dying plant fades
/// from them as its colour drains. Founders have no rods; their side eyes' cones are tuned to the
/// plants' green, so those eyes barely see the violet founders, and their forward eye's to violet,
/// so it sees other sabpoles and not plants.
///
/// Size doesn't count. Distances are the short way round the wrapping world.
/// </remarks>
public static class Vision
{
    /// <summary>
    /// Fills <paramref name="sights"/> with what each of the viewer's eyes' rods and cones see, in the
    /// order of <see cref="Brains.BrainBlueprint.Sensors"/>.
    /// </summary>
    public static void See(Sabpole viewer, float rotation, WorldGrid grid, float[] sights)
    {
        var eyes = viewer.Genome.Brain.Eyes;
        Array.Clear(sights);
        if (eyes.Length == 0) return;

        var reach = eyes.Max(eye => eye.Range);

        void add(Vector2 position, float hue, float saturation)
        {
            var offset = SabpolesSpace.Offset(viewer.Position, position);
            var distance = offset.Length();
            if (distance >= reach) return;

            // Negative angles are to the left, since positive is clockwise on screen.
            var angle = EyeGenes.Direction.Normalize(float.RadiansToDegrees(float.Atan2(offset.Y, offset.X) - rotation));

            var sensor = 0;
            foreach (var eye in eyes)
            {
                var rods = sensor;
                var cones = eye.HasRods ? rods + 1 : rods;
                sensor += eye.Sensors.Length;

                if (distance >= eye.Range) continue;

                var centrality = Centrality(EyeGenes.Direction.Difference(angle, eye.Direction), eye.FieldOfView);
                if (centrality <= 0) continue;

                var seen = (1 - (distance / eye.Range)) * centrality;
                if (eye.HasRods) sights[rods] += seen * eye.Rods;

                for (var i = 0; i < eye.Cones.Length; i++) sights[cones + i] += seen * Sensitivity(eye.Cones[i], hue) * saturation;
            }
        }

        foreach (var square in grid.Near(viewer.Position, reach))
        {
            foreach (var plant in square.Plants) add(plant.Position, viewer.World.Rules.PlantHue, plant.Freshness);

            foreach (var other in square.Sabpoles)
            {
                if (other != viewer) add(other.Position, other.Genome.Hue, other.Saturation);
            }
        }
    }

    /// <summary>
    /// How strongly a cone registers something of this hue, if it's fully saturated.
    /// </summary>
    private static float Sensitivity(ConeGene cone, float hue)
    {
        var off = Genes.Hue.Difference(hue, cone.Hue) / cone.HueWidth;

        return cone.Strength * float.Exp(-off * off);
    }

    /// <summary>
    /// How near the middle of an eye's field something is, from 1 in the middle to 0 at the edge
    /// and beyond, given how far off the middle it is and how wide the field is, both in degrees.
    /// </summary>
    private static float Centrality(float offMiddle, float fieldOfView) => float.Max(0, 1 - (offMiddle / (fieldOfView / 2)));
}
