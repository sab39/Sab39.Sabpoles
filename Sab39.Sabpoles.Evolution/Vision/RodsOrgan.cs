using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// An eye's rods, which respond to how much of anything is in view, whatever its colour.
/// </summary>
[Organ]
public sealed class RodsOrgan(OrganContext context) : SensorBase(context), IOrgan<RodsOrgan>
{
    public static string Name => "rods";

    /// <summary>
    /// The ID that an eye's rods always have, since an eye only ever has one lot of them.
    /// </summary>
    public static OrganId GetId(OrganId eye) => $"{eye}/rods";

    public static RodsOrgan AddTo(EyeOrgan eye, BodyBuilder builder) => builder.AddOrgan<RodsOrgan>(GetId(eye.Id), eye, builder.World.Get<VisionSettings>().GetStartingGene(nameof(Strength), rules => rules.NewSensorStrength));

    public override float GetResponse(float seen, IThing thing) => seen * Strength.Value;

    public static RodsOrgan Create(OrganContext context) => new(context);
}
