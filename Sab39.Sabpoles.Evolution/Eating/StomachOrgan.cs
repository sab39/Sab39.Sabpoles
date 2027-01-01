using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// What it takes to eat meat. That fills it, and it gets energy out of that over time.
/// </summary>
/// <remarks>
/// It takes up room that could have held energy, and gets in the way of eating plants: see <see cref="SabpoleBody.GetStorage"/> and <see cref="SabpoleBody.PlantEatingSpeed"/>. Eating itself is up to the body, since that's the same mouth as for plants.
/// </remarks>
[Organ]
public sealed class StomachOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<StomachOrgan>, IActiveOrgan
{
    public static string Name => "stomach";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "stomach";

    /// <summary>
    /// How big it is, for the size of its sabpole.
    /// </summary>
    [Gene(Min = Smallest, Max = 1.5f, DriftSize = 0.05f)]
    public Gene Size { get; private init; }

    public const float Smallest = 0.1f;

    /// <summary>
    /// How much of a corpse it eats per second while eating, in units of area.
    /// </summary>
    [Gene(Min = 0.1f, Max = 40, DriftSize = 0.1f)]
    public Gene MeatEatingEfficiency { get; private init; }

    /// <summary>
    /// How fast it digests, as a multiple of <see cref="MeatSettings.DigestionPerArea"/>.
    /// </summary>
    [Gene(Min = 0.1f, Max = 5, DriftSize = 0.05f)]
    public Gene DigestionSpeed { get; private init; }

    public static StomachOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// How big it is, of the sabpoles that have one.
    /// </summary>
    public static OrganMeasure SizeMeasure { get; } = new("stomachSize", "Stomach sizes", body => body.GetOrgan<StomachOrgan>()?.Size.Value) { Note = "Of those that have one." };

    public static IReadOnlyList<OrganMeasure> Measures => [SizeMeasure];

    /// <summary>
    /// How much there is in it, in the same units as <see cref="Universe.Corpse.Sustenance"/>.
    /// </summary>
    [State]
    public float Contents { get; private set; }

    /// <summary>
    /// How much it can hold, which grows as its sabpole does.
    /// </summary>
    public float GetCapacity(Sabpole sabpole) => sabpole.World.Get<MeatSettings>().StomachCapacityPerArea * Size.Value * sabpole.Area;

    /// <summary>
    /// How full it is, from 0 to 1.
    /// </summary>
    public float GetFullness(Sabpole sabpole) => float.Clamp(Contents / GetCapacity(sabpole), 0, 1);

    /// <summary>
    /// Puts in what's just been eaten.
    /// </summary>
    internal void Fill(float sustenance) => Contents += sustenance;

    /// <summary>
    /// How much of the energy in what's digested a sabpole gets, as a fraction: less the better it is at eating plants.
    /// </summary>
    public float GetDigestionEfficiency(Sabpole sabpole)
        => float.Exp2(-Parent.PlantEatingEfficiency.Value / sabpole.World.Get<MeatSettings>().DigestionHalvingPlantEating);

    /// <summary>
    /// Digests some of what's in it, weakened by poor health, but never more than there's room for the energy from, so that none of that is wasted.
    /// </summary>
    void IActiveOrgan.Act(Sabpole sabpole, float seconds)
    {
        if (Contents <= 0) return;

        var energyPerUnit = sabpole.World.EnergyMultiplier * GetDigestionEfficiency(sabpole);
        if (energyPerUnit <= 0) return;

        var most = sabpole.World.Get<MeatSettings>().DigestionPerArea * DigestionSpeed.Value * sabpole.Area * sabpole.Effectiveness * seconds;
        var room = float.Max(0, sabpole.Capacity - sabpole.Energy) / energyPerUnit;
        var digested = float.Min(Contents, float.Min(most, room));

        Contents -= digested;
        sabpole.GainFromMeat(digested * energyPerUnit);
    }

    // What it costs.

    /// <summary>
    /// How big it is, how fast it digests, and being able to eat meat, which costs what being able to eat plants does. Each goes by itself.
    /// </summary>
    public static OrganUpkeep GetUpkeep(OrganCostContext context)
    {
        var stomach = (StomachOrgan)context.Organs[0];
        var rules = context.World.Get<MeatSettings>();

        var size = rules.StomachUpkeep * SuperLinear.Of(stomach.Size.Value, rules.SteepStomach);
        var digestion = rules.DigestionUpkeep * SuperLinear.Of(stomach.DigestionSpeed.Value, rules.SteepDigestion);
        var eating = context.World.Get<EatingSettings>().GetUpkeep(stomach.MeatEatingEfficiency.Value, context.Sabpole is null ? 0 : context.Body.WillingnessToEat);

        return new(context.World.Get<BodySettings>().RestingCostPerArea * (size + digestion + eating));
    }

    /// <summary>
    /// Less for a small one, but never more than one part.
    /// </summary>
    public static float GetComplexity(OrganCostContext context)
    {
        var size = ((StomachOrgan)context.Organs[0]).Size.Value;
        return float.Min(1, size * size);
    }

    /// <summary>
    /// What's in it is heavy.
    /// </summary>
    public static float GetExtraWeight(OrganCostContext context)
    {
        if (context.Sabpole is not { } sabpole) return 0;

        var stomach = (StomachOrgan)context.Organs[0];
        return context.World.Get<MeatSettings>().FullStomachMass * stomach.Size.Value * stomach.GetFullness(sabpole);
    }
}