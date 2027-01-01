using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Sleep;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// What it takes to eat meat. That fills it, and it gets energy out of that over time.
/// </summary>
/// <remarks>
/// It gets in the way of eating plants: see <see cref="SabpoleBody.PlantEatingSpeed"/>. What's in it is on top of the energy its sabpole can hold. Eating itself is up to the body, since that's the same mouth as for plants.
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
    /// How big it is, for the size of its sabpole. Smaller than <see cref="LeastWorking"/>, it's dormant.
    /// </summary>
    [Gene(Min = Smallest, Max = 1.5f, DriftSize = 0.05f)]
    public Gene Size { get; private init; }

    /// <summary>
    /// Not much smaller than <see cref="LeastWorking"/>, so that one that's dormant is never many generations away from working again.
    /// </summary>
    public const float Smallest = 0.4f;

    /// <summary>
    /// How big it has to be to do anything at all. What a new one starts as is <see cref="MeatSettings.NewStomachSize"/>.
    /// </summary>
    /// <remarks>
    /// Big enough that one that only just works can be lived on. Any that works rules out living on plants, so if smaller ones did but could hardly digest anything, those with them would starve, and there'd be no way from one diet to the other except by gaining or losing one.
    /// </remarks>
    public const float LeastWorking = 0.5f;

    /// <summary>
    /// Whether it's too small to work. Then it's as if it weren't there, its receptor included: it does nothing, costs nothing and gets in the way of nothing. But it can still grow back over generations.
    /// </summary>
    public override bool IsUseless => Size.Value < LeastWorking;

    /// <summary>
    /// How much of a corpse it eats per second while eating, in units of area.
    /// </summary>
    [Gene(Min = 0.1f, Max = 40, DriftSize = 0.1f)]
    public Gene MeatEatingEfficiency { get; private init; }

    /// <summary>
    /// How fast it digests, as a multiple of <see cref="MeatSettings.DigestedEnergyPerArea"/>.
    /// </summary>
    [Gene(Min = 0.1f, Max = 5, DriftSize = 0.05f)]
    public Gene DigestionSpeed { get; private init; }

    public static StomachOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// How big it is, of the sabpoles that have one.
    /// </summary>
    public static OrganMeasure SizeMeasure { get; } = new("stomachSize", "Stomach sizes", body => body.Stomach?.Size.Value) { Note = "Of those that have one that's big enough to work." };

    public static IReadOnlyList<OrganMeasure> Measures => [SizeMeasure];

    /// <summary>
    /// How much there is in it, where 1 fills one of size 1 for each unit of its sabpole's area. How much energy that'll give goes by its <see cref="Richness"/> as well.
    /// </summary>
    [State]
    public float Contents { get; private set; }

    /// <summary>
    /// How rich what's in it is on average: see <see cref="Universe.Corpse.Richness"/>. The less it is, the faster it's used up for the same amount of energy.
    /// </summary>
    /// <remarks>
    /// 1 until it's eaten anything, which is also what's in one that was saved before this was kept.
    /// </remarks>
    [State]
    public float Richness { get; private set; } = 1;

    /// <summary>
    /// How much it can hold, which grows as its sabpole does.
    /// </summary>
    public float GetCapacity(Sabpole sabpole) => Size.Value * sabpole.Area;

    /// <summary>
    /// How full it is, from 0 to 1.
    /// </summary>
    public float GetFullness(Sabpole sabpole) => float.Clamp(Contents / GetCapacity(sabpole), 0, 1);

    /// <summary>
    /// Puts in what's just been eaten, mixed with whatever's in there already.
    /// </summary>
    internal void Fill(float amount, float richness)
    {
        if (amount <= 0) return;

        var before = Contents;
        Contents += amount;
        Richness = before <= 0 ? richness : float.Lerp(Richness, richness, amount / Contents);
    }

    /// <summary>
    /// How much of the energy in what's digested a sabpole gets, as a fraction: less the better it is at eating plants, and less for a small stomach if <see cref="MeatSettings.HalfDigestingStomach"/> says so.
    /// </summary>
    public float GetDigestionEfficiency(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<MeatSettings>();
        var forPlants = float.Exp2(-Parent.PlantEatingEfficiency.Value / rules.DigestionHalvingPlantEating);

        return rules.HalfDigestingStomach <= 0 ? forPlants : forPlants * (1 - float.Exp2(-float.Pow(Size.Value / rules.HalfDigestingStomach, rules.StomachDigestionExponent)));
    }

    private float GetEnergyPerUnit(Sabpole sabpole) => sabpole.World.Get<MeatSettings>().StomachEnergy * Richness * GetDigestionEfficiency(sabpole);

    /// <summary>
    /// How much energy its sabpole would get from everything that's in it.
    /// </summary>
    internal float GetEnergy(Sabpole sabpole) => Contents <= 0 ? 0 : Contents * GetEnergyPerUnit(sabpole);

    /// <summary>
    /// Digests some of what's in it, weakened by poor health, but never more than there's room for the energy from, so that none of that is wasted. It's faster while it's asleep.
    /// </summary>
    void IActiveOrgan.Act(Sabpole sabpole, float seconds)
    {
        var fastest = sabpole.World.Get<MeatSettings>().DigestedEnergyPerArea * DigestionSpeed.Value * sabpole.Area * sabpole.Effectiveness * seconds;
        if (sabpole.IsAsleep) fastest *= sabpole.World.Get<SleepSettings>().SleepingDigestion;
        var room = float.Max(0, sabpole.Capacity - sabpole.Energy);

        Digested = Digest(sabpole, float.Min(fastest, room));
    }

    /// <summary>
    /// How much energy it gave the last time it digested anything in the ordinary way.
    /// </summary>
    internal float Digested { get; private set; }

    /// <summary>
    /// Gets this much energy out of what's in it, or as much as there is.
    /// </summary>
    /// <returns>How much that was.</returns>
    internal float Digest(Sabpole sabpole, float most)
    {
        if (Contents <= 0) return 0;

        var energyPerUnit = GetEnergyPerUnit(sabpole);
        if (energyPerUnit <= 0)
        {
            // Worth nothing at all, so it's used up straight away rather than staying there for good.
            Contents = 0;
            return 0;
        }

        var all = Contents * energyPerUnit;
        var energy = float.Min(all, most);

        // So that rounding never leaves a last trace of it.
        Contents = energy >= all ? 0 : Contents - (energy / energyPerUnit);
        sabpole.GainFromMeat(energy);

        return energy;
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