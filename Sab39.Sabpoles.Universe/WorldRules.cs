namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The rules of the world itself, whatever lives in it.
/// </summary>
[Settings]
public sealed class WorldRules
{
    /// <summary>
    /// The hue plants are, in degrees round the colour wheel: the green they are drawn in, and what
    /// eyes are tuned to.
    /// </summary>
    [Rule("Plants", Max = 360)]
    public float PlantHue { get; set; } = 101;

    /// <summary>
    /// How strongly the water slows moving and turning, as the fraction of speed lost per second.
    /// </summary>
    /// <remarks>
    /// A sabpole's top speed is its thrust's acceleration divided by this.
    /// </remarks>
    [Rule("Swimming")]
    public float WaterDrag { get; set; } = 1;

    /// <summary>
    /// How strongly the water slows turning, as the fraction of turning speed lost per second.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="WaterDrag"/>, and high enough that the tail swinging a sabpole
    /// round settles with only a slight overshoot rather than wagging back and forth.
    /// </remarks>
    [Rule("Swimming")]
    public float TurnDrag { get; set; } = 5;

    /// <summary>
    /// How plentiful energy is: eating a plant gives this many times as much, and meat is this many times as filling. It makes no difference to what anything costs, or to how much a sabpole can hold.
    /// </summary>
    /// <remarks>
    /// One knob for how easy it is to live. What balancing does multiplies it, but only for plants: see <see cref="BalancingStrength"/>.
    /// </remarks>
    [Rule("Energy and aging", Min = 0.001f)]
    public float EnergyMultiplier { get; set; } = 0.25f;

    /// <summary>
    /// How big each square of the world's grid is, in world units. Everything that needs finding by
    /// where it is - plants, sabpoles, nourishment - is kept by square.
    /// </summary>
    [Rule("Nourishment", Min = 5, Max = 100, IsFixedOnceBuilt = true)]
    public float GridSquareSize { get; set; } = 10;

    /// <summary>
    /// How much energy a fresh plant holds per unit of its area. A dying one holds less, in
    /// proportion to how fresh it still is.
    /// </summary>
    /// <remarks>
    /// So a plant of radius 1 holds 10, as the fixed-size plants before growing ones did.
    /// </remarks>
    [Rule("Plants", Min = 0.001f)]
    public float PlantEnergyPerArea { get; set; } = 10 / float.Pi;

    /// <summary>
    /// How much area a plant gains per second while it's growing.
    /// </summary>
    /// <remarks>
    /// Constant in area, so radius grows as the square root of time.
    /// </remarks>
    [Rule("Plants")]
    public float PlantGrowthPerSecond { get; set; } = 0.18f;

    /// <summary>
    /// How big a newly sprouted plant is.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float SeedlingRadius { get; set; } = 0.3f;

    /// <summary>
    /// How often seedlings sprout: tries per second, per unit of fully fertile ground, anywhere the
    /// ground is fertile whether or not any plant is near.
    /// </summary>
    /// <remarks>
    /// Each try is somewhere picked in proportion to how fertile the ground is, takes root as often
    /// as the ground there isn't crowded, and fails if a plant is already there or the ground can't
    /// spare <see cref="SeedlingNourishment"/> and <see cref="SeedlingReserve"/>. Slowed as the
    /// world fills towards <see cref="PlantCap"/>. So a fully fertile square tries at a seedling
    /// about every two seconds.
    /// </remarks>
    [Rule("Plants")]
    public float SeedlingsPerFertileArea { get; set; } = 0.006f;

    /// <summary>
    /// How many plants the world can hold. A soft cap: sprouting slows by the square of how full
    /// the world is, so it hardly bites until well past half full, and stops altogether here.
    /// </summary>
    [Rule("Plants", Min = 1)]
    public int PlantCap { get; set; } = 3000;

    /// <summary>
    /// The fraction of each square's nourishment that fades away each second.
    /// </summary>
    [Rule("Nourishment", Max = 1)]
    public float NourishmentFadePerSecond { get; set; } = 1 / 60f;

    /// <summary>
    /// How much nourishment each square loses a second on top of <see cref="NourishmentFadePerSecond"/>, however much it has, down to none.
    /// </summary>
    /// <remarks>
    /// Next to nothing where there's much of it. But a fraction of hardly any is even less, so without this, what spreads and drifts into open water never quite goes.
    /// </remarks>
    [Rule("Nourishment")]
    public float NourishmentLossPerSecond { get; set; } = 0.005f;

    /// <summary>
    /// How quickly nourishment spreads out to the squares round it: the fraction of the difference
    /// between a square and the average of its four neighbours that goes per second, smoothing what's
    /// left in one place into a hill around it.
    /// </summary>
    [Rule("Nourishment")]
    public float NourishmentBlendPerSecond { get; set; } = 1;

    /// <summary>
    /// How much nourishment in a square makes the ground there fertile: at this much it's 63%
    /// fertile, rising towards fully fertile with more. Eating a unit of plant area leaves a unit of
    /// it.
    /// </summary>
    [Rule("Nourishment", Min = 0.001f)]
    public float FertileNourishment { get; set; } = 3;

    /// <summary>
    /// How much nourishment a sabpole leaves just by being somewhere, per unit of its body area per
    /// second, up to <see cref="PresenceNourishmentCap"/>.
    /// </summary>
    /// <remarks>
    /// Meant to be enough that a cluster of plants with trunks keeps going for as long as there are sabpoles living in it, but not without them: see
    /// <see cref="TrunkedDyingNourishmentPerArea"/>.
    /// </remarks>
    [Rule("Nourishment")]
    public float PresenceNourishmentPerArea { get; set; } = 0.015f;

    /// <summary>
    /// The most nourishment each grid square gets a second from however many sabpoles are in it.
    /// </summary>
    /// <remarks>
    /// So a few spread out leave more each than a crowd does, which helps small groups to last and big ones not to grow without limit. About what one leaves.
    /// </remarks>
    [Rule("Nourishment")]
    public float PresenceNourishmentCap { get; set; } = 0.05f;

    /// <summary>
    /// How much nourishment a corpse leaves where it is as it decays, per unit of the area it loses, up to <see cref="DeathNourishmentCap"/>.
    /// </summary>
    /// <remarks>
    /// A lot, so a die-off seeds the regrowth that comes after it. But it's meant not to be quite enough to keep plants going along with
    /// what they give back themselves (<see cref="DyingNourishmentPerArea"/>), so that they depend on drops too: see <see cref="DropHalvingCover"/>.
    /// </remarks>
    [Rule("Nourishment")]
    public float DeathNourishmentPerArea { get; set; } = 2.5f;

    /// <summary>
    /// The most nourishment each grid square gets at once from sabpoles dying there. After that it gets no more than the same again for every <see cref="DeathNourishmentCapTime"/>, however
    /// many do.
    /// </summary>
    /// <remarks>
    /// For the same reason as <see cref="PresenceNourishmentCap"/>. About what one leaves.
    /// </remarks>
    [Rule("Nourishment")]
    public float DeathNourishmentCap { get; set; } = 7;

    /// <summary>
    /// About how long a grid square takes to be able to get as much nourishment from deaths again, in seconds.
    /// </summary>
    [Rule("Nourishment", Min = 1)]
    public float DeathNourishmentCapTime { get; set; } = 300;

    /// <summary>
    /// How long a corpse that nothing eats takes to decay away, in seconds. It loses as much of its area a second all along, and leaves the nourishment in that as it goes.
    /// </summary>
    [Rule("Corpses and meat", Min = 0.1f)]
    public float CorpseDecayTime { get; set; } = 600;

    /// <summary>
    /// How many times heavier than a sabpole its size a corpse is, for how much the water carries it along.
    /// </summary>
    [Rule("Corpses and meat", Min = 1)]
    public float CorpseWeight { get; set; } = 30;

    /// <summary>
    /// What hue corpses are, in degrees round the colour wheel.
    /// </summary>
    [Rule("Corpses and meat", Max = 360)]
    public float CorpseHue { get; set; } = 12;

    /// <summary>
    /// How rich a corpse has to be for its colour to be half as strong as it could ever be. Twice as rich makes it three quarters as strong, and so on. It's greyer the poorer it is, both on screen and to cones.
    /// </summary>
    /// <remarks>
    /// Most of those that lived on plants are worth a bit over 1, and one killed while it was full of energy 2 or more. It never gets all the way, so a richer one always looks it.
    /// </remarks>
    [Rule("Corpses and meat", Min = 0.01f)]
    public float HalfColourCorpseRichness { get; set; } = 1;

    /// <summary>
    /// How much nourishment a seedling uses up from the square it takes root in.
    /// </summary>
    [Rule("Nourishment")]
    public float SeedlingNourishment { get; set; } = 1;

    /// <summary>
    /// How much more nourishment than <see cref="SeedlingNourishment"/> a square has to hold for a
    /// seedling to take root there, so that it has something to grow on.
    /// </summary>
    [Rule("Nourishment")]
    public float SeedlingReserve { get; set; } = 0.5f;

    /// <summary>
    /// How much nourishment a plant uses up from the square under it, per unit of area it grows,
    /// while it's tiny. It's cheaper while it's growing back onto a trunk: see <see cref="RegrowthCost"/>.
    /// </summary>
    /// <remarks>
    /// Rising with size: see <see cref="GrowthCostDoublingArea"/>. A plant whose square can't pay for
    /// a step of growth stops growing for good, unless it's growing back, so how much nourishment there is sets how big plants
    /// get.
    /// </remarks>
    [Rule("Nourishment")]
    public float GrowthNourishmentPerArea { get; set; } = 0.15f;

    /// <summary>
    /// How much area a plant has when growing costs twice what it costs a seedling, and three times
    /// at twice this, and so on: growing costs <see cref="GrowthNourishmentPerArea"/> times one plus
    /// the plant's area over this.
    /// </summary>
    [Rule("Nourishment", Min = 0.001f)]
    public float GrowthCostDoublingArea { get; set; } = 3;

    /// <summary>
    /// How long a plant takes to die once it stops growing, in seconds: it fades from fresh to
    /// nothing over this long, then goes.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float PlantDyingTime { get; set; } = 30;

    /// <summary>
    /// How much nourishment a plant without a trunk gives back to the square under it as it dies, per unit of its
    /// area, spread over its dying. For those with one, see <see cref="TrunkedDyingNourishmentPerArea"/>.
    /// </summary>
    /// <remarks>
    /// At 1, plants give back more than they use up by growing, so they spread by themselves until there are nearly <see cref="PlantCap"/>. At this, they die out unless
    /// something else nourishes the ground, which is sabpoles dying and drops: see <see cref="DeathNourishmentPerArea"/>.
    /// </remarks>
    [Rule("Nourishment")]
    public float DyingNourishmentPerArea { get; set; } = 0.75f;

    /// <summary>
    /// How near a plant has to be, centre to centre, to crowd the ground and make it less fertile.
    /// </summary>
    /// <remarks>
    /// What bounds how thickly plants grow on fertile ground: raise it for fewer, sparser plants.
    /// </remarks>
    [Rule("Plants")]
    public float CrowdingReach { get; set; } = 4;

    /// <summary>
    /// How many plants within <see cref="CrowdingReach"/> make the ground not fertile at all. Fewer
    /// take fertility away as the square of what's left: one leaves 44% of it, two 11%.
    /// </summary>
    [Rule("Plants", Min = 0.01f)]
    public float FullyCrowdedNeighbours { get; set; } = 3;

    /// <summary>
    /// How big a plant has to get to have a trunk, as its radius. That stays when the rest of it has been eaten or has died, and it grows back from it.
    /// </summary>
    [Rule("Trunks", Min = 0.01f)]
    public float TrunkFormingRadius { get; set; } = 1.5f;

    /// <summary>
    /// How far a plant's trunk reaches, as a fraction of the biggest radius it's had. At 0, there aren't any trunks.
    /// </summary>
    /// <remarks>
    /// Trunks count as plants for blocking currents and for eddies, and nothing else can grow there. They can't be eaten.
    /// </remarks>
    [Rule("Trunks", Max = 1)]
    public float TrunkRadiusFraction { get; set; } = 0.5f;

    /// <summary>
    /// How long after losing the rest of it a plant can start to grow back from its trunk, in seconds.
    /// </summary>
    [Rule("Trunks")]
    public float RegrowthCooldown { get; set; } = 1;

    /// <summary>
    /// How much nourishment there has to be in a plant's square for it to start growing back from its trunk. Once it's started, it doesn't stop for want of any.
    /// </summary>
    [Rule("Trunks")]
    public float RegrowthNourishment { get; set; } = 0.3f;

    /// <summary>
    /// How much nourishment growing back onto a trunk uses up for each unit of area, as a fraction of what growing past that would: see
    /// <see cref="GrowthNourishmentPerArea"/>. If there isn't that much, it uses what there is and grows all the same.
    /// </summary>
    /// <remarks>
    /// It's <see cref="RegrowthSpeed"/> times as fast, so at half as much for its area it uses up twice as much a second.
    /// </remarks>
    [Rule("Trunks")]
    public float RegrowthCost { get; set; } = 0.5f;

    /// <summary>
    /// How many times as fast as usual a plant with a trunk grows until it's as big as it takes to have a trunk that size: the biggest it's been.
    /// </summary>
    [Rule("Trunks", Min = 0.01f)]
    public float RegrowthSpeed { get; set; } = 4;

    /// <summary>
    /// How much nourishment a plant with a trunk gives back to the square under it as all but that dies, per unit of its area, in place of
    /// <see cref="DyingNourishmentPerArea"/>.
    /// </summary>
    /// <remarks>
    /// Much less than others, since growing back uses so little up. It's meant not to be quite enough to keep plants going by themselves, but to be with sabpoles living
    /// among them: see <see cref="PresenceNourishmentPerArea"/>.
    /// </remarks>
    [Rule("Trunks")]
    public float TrunkedDyingNourishmentPerArea { get; set; } = 0.1f;

    /// <summary>
    /// How much nourishment a trunk gives back to the square it's in when it dies, per unit of its area.
    /// </summary>
    [Rule("Trunks")]
    public float DyingTrunkNourishmentPerArea { get; set; } = 0.25f;

    /// <summary>
    /// How big bare trunks look to eyes, as a fraction of how big they are. They're the same hue as a fresh plant.
    /// </summary>
    [Rule("Trunks", Max = 1)]
    public float TrunkApparentSize { get; set; } = 0.1f;

    /// <summary>
    /// How long a trunk lasts without enough nourishment to grow back, in seconds, not counting <see cref="RegrowthCooldown"/>, where there's half as much as it needs. It starts again each
    /// time it does grow back. How much there is makes it longer or shorter: see <see cref="TrunkStarvingSpeed"/>.
    /// </summary>
    [Rule("Trunks")]
    public float TrunkStarvingTime { get; set; } = 300;

    /// <summary>
    /// How many times as fast as <see cref="TrunkStarvingTime"/> says a trunk starves where there's no nourishment at all. The nearer there is to <see cref="RegrowthNourishment"/>, the slower,
    /// evenly down to hardly at all where there's only just too little.
    /// </summary>
    /// <remarks>
    /// So at 2, half as much as it needs is what makes it 1.
    /// </remarks>
    [Rule("Trunks")]
    public float TrunkStarvingSpeed { get; set; } = 2;

    /// <summary>
    /// How many sabpoles the world has to reach before it stops founding them, and is left to itself.
    /// </summary>
    [Rule("Founders and drops")]
    public int StartingPopulation { get; set; } = 30;


    /// <summary>
    /// How few sabpoles there have to be for founders to start being spawned again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    [Rule("Founders and drops")]
    public int RefoundingPopulation { get; set; } = 10;

    /// <summary>
    /// Whether founders fade out as the population grows, and back in as it shrinks, rather than stopping and starting at
    /// <see cref="StartingPopulation"/> and <see cref="RefoundingPopulation"/>.
    /// </summary>
    /// <remarks>
    /// They come at their full rate up to one population and not at all from another, and in between slow
    /// down evenly from the one to the other.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundingFades { get; set; } = true;

    /// <summary>
    /// The most sabpoles there can be for founders to come at their full rate, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int FullFoundingPopulation { get; set; } = 20;

    /// <summary>
    /// How many sabpoles there have to be for no founders to come at all, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int NoFoundingPopulation { get; set; } = 175;


    /// <summary>
    /// How many founders are spawned into a thicket at once.
    /// </summary>
    [Rule("Founders and drops")]
    public int FounderBatch { get; set; } = 1;

    /// <summary>
    /// How long, at least, between batches of founders, in seconds.
    /// </summary>
    [Rule("Founders and drops")]
    public float FounderBatchInterval { get; set; } = 1;

    /// <summary>
    /// How much fresh plant area there has to be within <see cref="ThicketReach"/> of somewhere for
    /// it to count as a thicket that can feed a batch of founders. A dying plant counts for its area
    /// times how fresh it still is.
    /// </summary>
    [Rule("Founders and drops")]
    public float ThicketArea { get; set; } = 10;

    /// <summary>
    /// Whether founders are spawned into the best thicket there is, rather than into any of them,
    /// picked at random.
    /// </summary>
    /// <remarks>
    /// The best stays the best for a while, so batches tend to land in the same place.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundersPickBestThicket { get; set; }

    /// <summary>
    /// How far round somewhere counts towards whether it's a thicket.
    /// </summary>
    [Rule("Founders and drops")]
    public float ThicketReach { get; set; } = 15;

    /// <summary>
    /// How far founders are spawned from any sabpole already alive, at least, so they don't compete
    /// for food others are already eating.
    /// </summary>
    [Rule("Founders and drops")]
    public float FounderClearance { get; set; }

    /// <summary>
    /// How hard to push a population back towards being in range, by having plants give less energy when it's heading for too many
    /// sabpoles and more when it's heading for too few. At 0, not at all. At 1, they give half as much when
    /// it's heading for twice too many, and at 2, a quarter. It makes no difference to meat.
    /// </summary>
    [Rule("Balancing the population", Max = 10)]
    public float BalancingStrength { get; set; } = 0.2f;

    /// <summary>
    /// Whether to leave a world alone until its population is first heading for more than <see cref="BalancingMostPopulation"/>. From then
    /// on, it's balanced both ways.
    /// </summary>
    /// <remarks>
    /// What holds a new world back is mostly sabpoles not meeting, which more energy doesn't do much for, except to make it boom faster once they do.
    /// </remarks>
    [Rule("Balancing the population")]
    public bool BalancingAwaitsBoom { get; set; } = true;

    /// <summary>
    /// The fewest sabpoles that count as in range, for <see cref="BalancingStrength"/>.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public int BalancingLeastPopulation { get; set; } = 300;

    /// <summary>
    /// The most sabpoles that count as in range, for <see cref="BalancingStrength"/>.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public int BalancingMostPopulation { get; set; } = 600;

    /// <summary>
    /// How far ahead to look for where the population is heading, in seconds, if it goes on growing or shrinking as fast as
    /// it lately has. At 0, only how many there are now counts.
    /// </summary>
    [Rule("Balancing the population", Max = 3600)]
    public float BalancingLookAhead { get; set; } = 600;

    /// <summary>
    /// How long how fast the population is growing is averaged over, in seconds: the time constant of an exponential moving
    /// average.
    /// </summary>
    [Rule("Balancing the population", Min = 0.1f)]
    public float BalancingSmoothing { get; set; } = 120;

    /// <summary>
    /// How long a slower push takes to build up while the population goes on heading out of range, in seconds: the time it
    /// takes to halve what eating gives while it's heading for twice too many sabpoles, or double it for half as many as
    /// there should be. It stays as it is while the population is heading for somewhere in range, and while founders are coming.
    /// If it was making energy scarcer and the population is heading for too few, or more plentiful and it's heading for too many, it eases off
    /// instead: see <see cref="BalancingEasingOffTime"/>. At 0, there isn't one.
    /// </summary>
    /// <remarks>
    /// On top of what <see cref="BalancingStrength"/> does straight away, but only if that isn't 0.
    /// </remarks>
    [Rule("Balancing the population")]
    public float BalancingBuildUpTime { get; set; } = 1500;

    /// <summary>
    /// How long that slower push takes to ease off, in seconds, when it's pulling the opposite way from the push that's made straight away. It's
    /// measured as <see cref="BalancingBuildUpTime"/> is: the time it takes to halve or double what eating gives while the population is heading
    /// for twice too many or half as many as there should be.
    /// </summary>
    /// <remarks>
    /// Shorter than that, since pulling opposite ways most likely means that a boom or a crash has started.
    /// </remarks>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingEasingOffTime { get; set; } = 300;

    /// <summary>
    /// The most that balancing can do: how many times less or more energy it can make eating give.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingLimit { get; set; } = 50;

    /// <summary>
    /// How fast the steady part of the current flows, the same everywhere, in world units per second.
    /// </summary>
    [Rule("Currents")]
    public float CurrentSpeed { get; set; } = 1.5f;

    /// <summary>
    /// Which way the steady part of the current flows, in degrees clockwise from the right of the
    /// screen: a bit north of west.
    /// </summary>
    [Rule("Currents", Max = 360)]
    public float CurrentDirection { get; set; } = 202.5f;

    /// <summary>
    /// How fast the part of the current that varies from place to place and over time flows, on
    /// average, in world units per second.
    /// </summary>
    [Rule("Currents")]
    public float CurrentVariation { get; set; } = 1.25f;

    /// <summary>
    /// About how long the varying part of the current takes to change completely, in seconds.
    /// </summary>
    [Rule("Currents", Min = 0.01f)]
    public float CurrentPeriod { get; set; } = 90;

    /// <summary>
    /// The most mass, which is to say body area, that the current carries along at its full speed.
    /// Anything heavier drifts more slowly in inverse proportion.
    /// </summary>
    [Rule("Currents")]
    public float CurrentMass { get; set; } = 2;

    /// <summary>
    /// How much plants block the steady part of the current, where they grow and for some way downstream: the fraction of its speed it loses
    /// is this times how much of a cone upstream is thicket. At 1, it stops altogether where all of it is. At 0, they don't block it at all.
    /// </summary>
    /// <remarks>
    /// So sabpoles aren't swept off food as easily, and there are fairly still pools behind plants.
    /// </remarks>
    [Rule("Currents", Max = 1)]
    public float SteadyBlocking { get; set; } = 0.95f;

    /// <summary>
    /// How much of the ground plants have to cover to block currents fully, as a fraction. Any less, and they block that much less. The default
    /// is about as dense as it takes for founders to come.
    /// </summary>
    [Rule("Currents", Min = 0.001f, Max = 1)]
    public float BlockingPlantCover { get; set; } = 0.015f;

    /// <summary>
    /// How far upstream plants shelter somewhere from either part of the current, in world units. Nearer ones count for more. At 0,
    /// only those right there do.
    /// </summary>
    [Rule("Currents", Max = 300)]
    public float ShelterReach { get; set; } = 40;

    /// <summary>
    /// How quickly the cone upstream that plants shelter somewhere in widens, in degrees either side.
    /// </summary>
    [Rule("Currents", Max = 80)]
    public float ShelterSpread { get; set; } = 20;

    /// <summary>
    /// How much plants block the varying part of the current, the same way as <see cref="SteadyBlocking"/>, but upstream is wherever the varying
    /// part is coming from there just then. At 0, they don't block it at all.
    /// </summary>
    [Rule("Currents", Max = 1)]
    public float VariationBlocking { get; set; } = 0.8f;

    /// <summary>
    /// How far round about plants count towards how dense they are somewhere, for blocking currents and for eddies, in world units, so that
    /// gaps between them don't matter. Nearer ones count for more. At 0, it's only those in the same grid square.
    /// </summary>
    [Rule("Currents", Max = 100)]
    public float PlantSmoothing { get; set; } = 15;

    /// <summary>
    /// How fast the water in an eddy flows where it's fastest, when it's at its strongest, in world units per second. Each is anything from
    /// half to one and a half times that. At 0, there are no eddies.
    /// </summary>
    [Rule("Eddies")]
    public float EddySpeed { get; set; } = 7;

    /// <summary>
    /// How strongly the water in an eddy spirals in towards the centre: how fast it goes inwards, as a fraction of how fast it goes round.
    /// </summary>
    [Rule("Eddies")]
    public float EddyInflow { get; set; } = 0.2f;

    /// <summary>
    /// How long an eddy lasts on average, fading in and out included, in seconds. Each is anything from half to one and a half times that.
    /// </summary>
    [Rule("Eddies", Min = 1)]
    public float EddyDuration { get; set; } = 12;

    /// <summary>
    /// How many eddies there would be at once for every 1,000 square units of ground where plants are dense, if there were always room for them. There
    /// are usually fewer, since they have to fit among the plants and not overlap each other too much.
    /// </summary>
    [Rule("Eddies", Max = 20)]
    public float EddyAmount { get; set; } = 4;

    /// <summary>
    /// How many sabpoles there have to be for every 1,000 square units round about to halve how strong eddies are, and halve how many begin as well.
    /// Twice as many quarter both, and so on.
    /// </summary>
    /// <remarks>
    /// So a few sabpoles are moved around their thicket for free, but a crowd has to find ways of its own to get around. Set it very high for crowds to make no difference.
    /// </remarks>
    [Rule("Eddies", Min = 0.01f)]
    public float EddyHalvingCrowd { get; set; } = 4;

    /// <summary>
    /// How far from the middle of an eddy sabpoles count towards how crowded it is there, in world units.
    /// </summary>
    [Rule("Eddies", Max = 300)]
    public float EddyCrowdReach { get; set; } = 40;

    /// <summary>
    /// How much of the ground plants have to cover to be dense enough for eddies, as a fraction. The default is about as dense as it takes for
    /// founders to come.
    /// </summary>
    [Rule("Eddies", Min = 0.001f, Max = 1)]
    public float EddyPlantCover { get; set; } = 0.015f;

    /// <summary>
    /// How far all round the water in an eddy there have to be dense plants, in world units, so that it stops well before it would push
    /// anything out into open water.
    /// </summary>
    [Rule("Eddies", Max = 100)]
    public float EddyMargin { get; set; } = 10;

    /// <summary>
    /// The least radius the circle an eddy follows can have, in world units.
    /// </summary>
    [Rule("Eddies", Min = 1, Max = 200)]
    public float EddyMinRadius { get; set; } = 7;

    /// <summary>
    /// The most radius the circle an eddy follows can have, in world units.
    /// </summary>
    [Rule("Eddies", Min = 1, Max = 200)]
    public float EddyMaxRadius { get; set; } = 30;

    /// <summary>
    /// The most radius an eddy can have and be a whole circle, all the way in to its centre, if it's entirely among dense plants. Any other
    /// is only an arc of its circle.
    /// </summary>
    [Rule("Eddies", Max = 200)]
    public float EddyWholeRadius { get; set; } = 12;

    /// <summary>
    /// How far either side of its circle the water in an eddy moves, as a fraction of the radius. A whole one reaches all the way in to its centre
    /// whatever this is.
    /// </summary>
    [Rule("Eddies", Min = 0.05f, Max = 1)]
    public float EddyBreadth { get; set; } = 0.7f;

    /// <summary>
    /// The least an eddy can be of a circle, in degrees. Where there isn't room for that among the plants, there's no eddy.
    /// </summary>
    [Rule("Eddies", Min = 1, Max = 360)]
    public float EddyShortestArc { get; set; } = 45;

    /// <summary>
    /// The most an eddy that isn't a whole circle can be of one, in degrees.
    /// </summary>
    [Rule("Eddies", Min = 1, Max = 360)]
    public float EddyLongestArc { get; set; } = 270;

    /// <summary>
    /// How much of the way into each other the circles of two eddies can be, as a fraction: at 0, they can only just touch, and at 1, they can be
    /// anywhere. One that's fading out doesn't stop another taking over from it.
    /// </summary>
    [Rule("Eddies", Max = 1)]
    public float EddyOverlap { get; set; } = 0.4f;

    /// <summary>
    /// How many of the eddies that aren't whole circles have to curve in towards the middle of the thicket, as a fraction. The rest curve any
    /// way there's room to.
    /// </summary>
    [Rule("Eddies", Max = 1)]
    public float EddyInwardness { get; set; } = 1;

    /// <summary>
    /// How far away plants count towards where the middle of the thicket is, for eddies to curve in towards, in world units.
    /// </summary>
    [Rule("Eddies", Min = 1, Max = 300)]
    public float EddyInwardReach { get; set; } = 80;

    /// <summary>
    /// How far before the place furthest out from the middle of the thicket an eddy that curves inwards can start, in degrees round its circle.
    /// Until it gets there, it's heading outwards.
    /// </summary>
    [Rule("Eddies", Max = 180)]
    public float EddyOutwardStart { get; set; } = 30;

    /// <summary>
    /// The furthest past that place it can go, in degrees. At 90 it ends heading straight inwards, and past 180 it would be heading out again.
    /// </summary>
    [Rule("Eddies", Min = 60, Max = 180)]
    public float EddyInwardTurn { get; set; } = 135;

    /// <summary>
    /// How strongly eddies tend to go the same way round as others nearby: at 1, always if those all go the same way, and at 0, either way
    /// is as likely.
    /// </summary>
    [Rule("Eddies", Max = 1)]
    public float EddyAgreement { get; set; } = 0.8f;

    /// <summary>
    /// How far away other eddies can be and still count as nearby, in world units. Nearer ones count for more.
    /// </summary>
    [Rule("Eddies", Min = 1)]
    public float EddyAgreementReach { get; set; } = 60;

    /// <summary>
    /// How much of the world plants and corpses have to cover between them to halve how much more nourishment drops than the least there ever is, as a fraction. Twice as much
    /// quarters it, and so on. A dying plant counts for its area times how fresh it still is, but never for less than its trunk.
    /// </summary>
    /// <remarks>
    /// The scarcer they are, the more often nourishment drops, the more there is in a drop, and the further it reaches: see <see cref="LeastDropping"/>.
    /// </remarks>
    [Rule("Founders and drops", Min = 0.00001f, Max = 1)]
    public float DropHalvingCover { get; set; } = 0.003f;

    /// <summary>
    /// How often nourishment drops however common plants are, as a fraction of how often it does when there aren't any. It never stops
    /// altogether. How big drops can get comes down the same way, from the most there can be to nearly the least.
    /// </summary>
    [Rule("Founders and drops", Min = 0.001f, Max = 1)]
    public float LeastDropping { get; set; } = 0.1f;

    /// <summary>
    /// The least time, in seconds, from one drop of nourishment landing somewhere at random to the
    /// next, when there aren't any plants. It's longer the more plants there are: see <see cref="DropHalvingCover"/>. The first lands at once.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinInterval { get; set; } = 1;

    /// <summary>
    /// The most time from one drop of nourishment to the next: see
    /// <see cref="NourishmentDropMinInterval"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxInterval { get; set; } = 3;

    /// <summary>
    /// The least nourishment a drop leaves in the square it's centred on. Squares round it get less,
    /// as a bell curve.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinPeak { get; set; } = 6;

    /// <summary>
    /// The most nourishment a drop leaves in the square it's centred on, when there aren't any plants. The more there are, the nearer
    /// the most comes to <see cref="NourishmentDropMinPeak"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxPeak { get; set; } = 20;

    /// <summary>
    /// The least far a drop of nourishment reaches: the standard deviation of its bell curve, in world
    /// units.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMinSpread { get; set; } = 8;

    /// <summary>
    /// The furthest a drop of nourishment reaches, when there aren't any plants. The more there are, the nearer the most comes to <see cref="NourishmentDropMinSpread"/>.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMaxSpread { get; set; } = 30;
}
