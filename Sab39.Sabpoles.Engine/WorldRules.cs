namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The rules of the world: the numbers to tweak to see what it does.
/// </summary>
/// <remarks>
/// Energy is measured so that a full sabpole holds one unit per unit of body area. Everything that
/// costs energy is in those units, so most of what is here reads as a fraction of a sabpole.
///
/// Every world has its own (see <see cref="World"/>), and any that can be set can be changed at any time
/// between ticks, except for what <see cref="RuleAttribute.IsFixedOnceBuilt"/> says. A rule defined in terms of
/// another follows it rather than being settable itself. The comments are what the settings screen
/// says about each: see <see cref="RuleDescriptor"/>.
/// </remarks>
public sealed class WorldRules
{
    /// <summary>
    /// How fast founders and newborns start out moving, in world units per second: as fast as the
    /// classic founders cruise.
    /// </summary>
    /// <remarks>
    /// Slow, so that a sabpole tends to stay in one area, which gives populations in different
    /// places the chance to drift apart.
    /// </remarks>
    [Rule("Swimming")]
    public float StartingSwimSpeed { get; set; } = 5;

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
    /// How hard full thrust accelerates a sabpole forward, in world units per second squared,
    /// whatever its size.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float MaxSwimAcceleration { get; set; } = 30;

    /// <summary>
    /// How hard fins can slow a sabpole to a stop, in world units per second squared, per unit of
    /// <see cref="Anatomy.MuscleStrength"/>. The tail does as much of it as it can first.
    /// </summary>
    [Rule("Swimming")]
    public float FinStopping { get; set; } = 7.5f;

    /// <summary>
    /// How hard a tail can slow a sabpole to a stop, in world units per second squared, per unit of
    /// <see cref="Anatomy.TailLength"/>, as well as whatever its fins can do.
    /// </summary>
    /// <remarks>
    /// So the shortest a tail can be does as much as the smallest fins can.
    /// </remarks>
    [Rule("Swimming")]
    public float TailStopping { get; set; } = 1.25f;

    /// <summary>
    /// How fast a full turn output asks a sabpole to turn, in radians per second. The turn output
    /// sets the turning speed it aims for, not how hard it pushes.
    /// </summary>
    [Rule("Swimming")]
    public float MaxTurnSpeed { get; set; } = 3;

    /// <summary>
    /// How quickly a sabpole closes the gap between how fast it is turning and how fast it wants
    /// to, in seconds: it pushes as if to get there in this long, as far as its tail allows.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float TurnResponseTime { get; set; } = 0.1f;

    /// <summary>
    /// The hardest a sabpole can push its turning, in radians per second squared, per unit of
    /// <see cref="Anatomy.TailLength"/>.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float MaxTurnAcceleration { get; set; } = 10;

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
    /// How strongly the tail's drag turns a sabpole to face the way it is moving, in radians per
    /// second squared per unit of sideways speed, per unit of <see cref="Anatomy.TailLength"/>.
    /// </summary>
    /// <remarks>
    /// Sideways speed being speed times the sine of the angle between facing and moving, so a
    /// sabpole knocked side-on at full speed swings round hard, and one barely drifting barely
    /// turns.
    /// </remarks>
    [Rule("Swimming")]
    public float TailStabilityPerLength { get; set; } = 0.5f;

    /// <summary>
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    [Rule("Energy and aging", Min = 0.001f)]
    public float EnergyPerArea { get; set; } = 1;

    /// <summary>
    /// How plentiful energy is: everything that costs energy costs this many times less. That's the same as plants,
    /// and what a sabpole can hold, being worth this many times more. It makes no difference to how fast anything ages.
    /// </summary>
    /// <remarks>
    /// One knob for how easy it is to live, without changing what costs more than what. It's done by costs so that
    /// changing it in a running world doesn't change how full anything already is.
    /// </remarks>
    [Rule("Energy and aging", Min = 0.001f)]
    public float EnergyMultiplier { get; set; } = 1;

    // What existing costs goes mostly by exertion and by how much of a brain there is: almost nothing for only being alive,
    // and most of it for swimming, turning and the brain. Calibrated so that between them they cost the classic founders
    // about a hundredth of their capacity a second. What more of anything costs is super-linear: see SuperLinear.

    /// <summary>
    /// How much energy only being alive costs, doing nothing, per unit of body area per second.
    /// </summary>
    /// <remarks>
    /// Almost nothing: a full sabpole that did nothing at all would last over an hour.
    /// </remarks>
    [Rule("Energy and aging")]
    public float RestingCostPerArea { get; set; } = 1f / 4800;

    /// <summary>
    /// How much energy each hidden neuron costs a full-grown sabpole a second, however big that is and whatever the
    /// neuron is doing, while there are few of them. The more there are, the more each costs: see <see cref="SteepNeurons"/>. One that's
    /// still growing pays less, in proportion to how much of its full-grown area it has.
    /// </summary>
    /// <remarks>
    /// So the same brain takes the same share of what it can hold all its life, but a bigger share for a
    /// kind that's small when it's full grown than for one that's big.
    /// </remarks>
    [Rule("Energy and aging")]
    public float NeuronCost { get; set; } = 0.045f;

    /// <summary>
    /// How much energy each connection in its brain costs a sabpole a second, in the same way as <see cref="NeuronCost"/>.
    /// The more there are, the more each costs: see <see cref="SteepConnections"/>.
    /// </summary>
    [Rule("Energy and aging")]
    public float ConnectionCost { get; set; } = 0.003f;

    /// <summary>
    /// About how many hidden neurons it takes for more of them to get a lot dearer. With this many they cost 1.7 times what they
    /// would if each cost the same, with twice as many 3.2 times and with three times as many 6.4 times.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepNeurons { get; set; } = 20;

    /// <summary>
    /// About how many connections it takes for more of them to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepConnections { get; set; } = 100;

    /// <summary>
    /// About how strong muscles have to be for using them to get a lot dearer for how hard they push, in the same way as
    /// <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepMuscles { get; set; } = 2;

    /// <summary>
    /// About how long a tail has to be for having it, and using it, to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepTail { get; set; } = 2;

    /// <summary>
    /// About how efficient eating has to be for it to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepEating { get; set; } = 20;

    /// <summary>
    /// How much more mass a sabpole that can hold twice as much energy for its size has, as a fraction. Mass makes it harder to get
    /// moving, stop and turn, and to push around.
    /// </summary>
    [Rule("Energy and aging", Max = 1)]
    public float StorageMass { get; set; } = 0.5f;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    [Rule("Energy and aging")]
    public float SwimmingCostPerArea { get; set; } = 1f / 48;

    /// <summary>
    /// What stopping with the tail costs, as a fraction of what the same push from the fins would. That costs
    /// what it does in swimming.
    /// </summary>
    [Rule("Energy and aging")]
    public float TailStoppingCostFraction { get; set; } = 0.5f;

    /// <summary>
    /// The least that trying to hold still costs, however little there is to stop, as a fraction of what stopping as
    /// hard as it's trying to would.
    /// </summary>
    /// <remarks>
    /// So that it's some effort even in calm water.
    /// </remarks>
    [Rule("Energy and aging", Max = 1)]
    public float LeastStoppingEffort { get; set; } = 0.1f;

    /// <summary>
    /// How much energy turning costs, per unit of body area per second, when pushing at
    /// <see cref="MaxTurnAcceleration"/>. Pushing less hard costs proportionally less, so turning
    /// steadily costs only what holding the turn against the water takes.
    /// </summary>
    public float TurnCostPerArea => SwimmingCostPerArea / 8;

    /// <summary>
    /// How much having a tail adds to the cost of staying alive, per unit of body area per second,
    /// per unit of <see cref="Anatomy.TailLength"/>: it's more body to keep.
    /// </summary>
    public float TailUpkeepPerArea => RestingCostPerArea * 0.2f;

    /// <summary>
    /// How much having one eye adds to the cost of staying alive, as a fraction of what only being alive costs. Each
    /// eye after it adds more: see <see cref="EyeCostGrowth"/>.
    /// </summary>
    [Rule("Energy and aging")]
    public float EyeUpkeep { get; set; } = 0.1f;

    /// <summary>
    /// How many times as much each eye costs as the one before it, in staying alive, in how long a child with it is
    /// carried and in giving birth to it.
    /// </summary>
    /// <remarks>
    /// At 2, two eyes cost 3 times what one does, three cost 7 times and four 15 times.
    /// </remarks>
    [Rule("Energy and aging", Min = 1)]
    public float EyeCostGrowth { get; set; } = 2;

    /// <summary>
    /// How much being able to eat adds to the cost of staying alive, for one that's as willing to eat as can be, as a fraction of what
    /// only being alive costs, per unit of <see cref="Anatomy.EatingEfficiency"/>. The same whether or not there's anything to eat.
    /// </summary>
    /// <remarks>
    /// Marginal: a classic founder pays an extra tenth of what resting costs for it.
    /// </remarks>
    [Rule("Energy and aging")]
    public float EatingUpkeep { get; set; } = 0.01f;

    /// <summary>
    /// How much of <see cref="EatingUpkeep"/> one that isn't willing to eat at all still pays, as a fraction.
    /// </summary>
    [Rule("Energy and aging", Max = 1)]
    public float LeastEatingUpkeep { get; set; } = 0.25f;

    /// <summary>
    /// How much more swimming, stopping and turning cost a sabpole that's as willing as can be to both father and mother, as a
    /// fraction. Less willingness costs proportionally less, and one that isn't doing any of those pays nothing for it.
    /// </summary>
    [Rule("Mating")]
    public float MatingWillingnessCost { get; set; } = 0.1f;

    /// <summary>
    /// How much of what a child could spend on exerting itself carrying it costs its mother, on top of what
    /// it would cost it to be alive: see <see cref="Pregnancy"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float CarriedExertion { get; set; } = 0.25f;

    /// <summary>
    /// How much more growing and carrying a child costs its mother, as a fraction, per unit of how different
    /// they are on average: see <see cref="Anatomy.DistanceTo"/>.
    /// </summary>
    /// <remarks>
    /// Small: a child is seldom more than a tenth different from its mother.
    /// </remarks>
    [Rule("Pregnancy and birth")]
    public float DistantChildPremium { get; set; } = 1;

    /// <summary>
    /// How much less energy a child gets from its mother, as a fraction, per unit of how different they are on average: see
    /// <see cref="Anatomy.DistanceTo"/>. She gives as much as ever, and what doesn't get to the child goes into the ground. One
    /// that's different enough gets nothing, and doesn't live.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float DistantChildWeakness { get; set; } = 2;

    /// <summary>
    /// How long a pregnancy lasts, in seconds, per unit of body area the child is born with. On top of that
    /// goes <see cref="PregnancySecondsPerPart"/>.
    /// </summary>
    /// <remarks>
    /// So two or three seconds for a gentle founder's child, and about thirty for a classic one's.
    /// </remarks>
    [Rule("Pregnancy and birth", Min = 0.001f)]
    public float PregnancySecondsPerArea { get; set; } = 0.9f;

    /// <summary>
    /// How much longer a pregnancy lasts, in seconds, for each part the child has, however big it is: each
    /// hidden neuron, eye's rods and cone, and having muscles and having a tail. What eyes have counts for more the
    /// more eyes there are: see <see cref="EyeCostGrowth"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnancySecondsPerPart { get; set; } = 1.5f;

    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    [Rule("Energy and aging")]
    public float GrowthCostPerArea { get; set; } = 0.25f;

    /// <summary>
    /// How much faster two sabpoles move apart after mating that worked, in world units per second between
    /// them.
    /// </summary>
    /// <remarks>
    /// With <see cref="WaterDrag"/> at 1, they get about as many units further apart as this.
    /// </remarks>
    [Rule("Mating")]
    public float MatingPush { get; set; } = 5;

    /// <summary>
    /// How much faster two sabpoles move apart after either tried to mate and nothing came of it, as for
    /// <see cref="MatingPush"/>.
    /// </summary>
    [Rule("Mating")]
    public float FailedMatingPush { get; set; } = 20;

    /// <summary>
    /// What mating costs each of a pair, as a fraction of its own capacity, when it works.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float MatingCostFraction { get; set; } = 0.05f;

    /// <summary>
    /// What trying to mate costs when nothing comes of it, as for <see cref="MatingCostFraction"/>.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float FailedMatingCostFraction { get; set; } = 0.01f;

    /// <summary>
    /// How much less likely a sabpole is to try to mother with one it's less likely to be fertile with. At 1, it's put off as often
    /// as they'd be infertile, and at 0, never.
    /// </summary>
    [Rule("Mating", Max = 1)]
    public float DistantMotheringReluctance { get; set; } = 1;

    /// <summary>
    /// How much each trait's dimorphism varies from child to child: the standard deviation of the
    /// noise added to it each time a trait is inherited.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float DimorphismSpread { get; set; } = 0.2f;


    /// <summary>
    /// What giving birth costs the mother, per unit of the newborn's body area, on top of the
    /// energy she hands over. On top of that goes <see cref="BirthCostPerPart"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float BirthCostPerArea { get; set; } = 0.2f;

    /// <summary>
    /// How much more giving birth costs the mother for each part the child has, however big it is, counted as
    /// they are for <see cref="PregnancySecondsPerPart"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float BirthCostPerPart { get; set; } = 0.34f;

    /// <summary>
    /// How full of energy a newborn is, as a fraction of its own capacity, if its mother has that much to
    /// give it. How full a founder is too.
    /// </summary>
    /// <remarks>
    /// A mother gives all she has if it takes that, and dies of it. So a child nearly as big as its mother is
    /// likely to kill her, which is what makes being born smaller worthwhile.
    /// </remarks>
    [Rule("Pregnancy and birth", Min = 0.01f, Max = 1)]
    public float NewbornEnergyFraction { get; set; } = 1;

    /// <summary>
    /// How much extra energy a pregnant sabpole can hold, as a fraction of what giving birth will cost her,
    /// filling the child with energy included: see <see cref="Pregnancy.ExtraCapacity"/>.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnantCapacityFraction { get; set; } = 0.5f;

    /// <summary>
    /// How much more energy than giving birth would take her a mother has to have for the child to grow at
    /// full speed, as a fraction of that. With less it grows slower, and with no more than it would take, not
    /// at all until <see cref="PregnancyPatience"/> starts to run out.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnancyComfort { get; set; } = 0.25f;

    /// <summary>
    /// How long a mother without enough energy to give birth can hold a pregnancy back for, in seconds, once
    /// it's been as long as it should have taken. She gets steadily worse at it, until after this long the
    /// child grows at full speed whatever that does to her. At 0 she never holds it back at all.
    /// </summary>
    [Rule("Pregnancy and birth")]
    public float PregnancyPatience { get; set; } = 60;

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
    public float PlantGrowthPerSecond { get; set; } = 0.15f;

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
    public float SeedlingsPerFertileArea { get; set; } = 0.005f;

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
    /// How much nourishment a sabpole leaves in the ground under it by eating, per unit of plant area
    /// it eats.
    /// </summary>
    /// <remarks>
    /// About what a small plant uses up in growing that much (see
    /// <see cref="GrowthNourishmentPerArea"/>), so that a crowd eating everything that sprouts doesn't
    /// keep the ground under it nourished by that alone.
    /// </remarks>
    [Rule("Nourishment")]
    public float EatenNourishmentPerArea { get; set; } = 0.25f;

    /// <summary>
    /// How much nourishment a sabpole leaves just by being somewhere, per unit of its body area per
    /// second.
    /// </summary>
    /// <remarks>
    /// Tiny: a classic founder leaves about a fortieth of a unit a second.
    /// </remarks>
    [Rule("Nourishment")]
    public float PresenceNourishmentPerArea { get; set; } = 0.0005f;

    /// <summary>
    /// How much nourishment a sabpole leaves where it dies, per unit of its body area.
    /// </summary>
    /// <remarks>
    /// A lot: a dead adult founder leaves fifty or so, enough to make the ground round it thoroughly
    /// fertile for a while, so a die-off seeds the regrowth that comes after it.
    /// </remarks>
    [Rule("Nourishment")]
    public float DeathNourishmentPerArea { get; set; } = 1;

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
    /// while it's tiny.
    /// </summary>
    /// <remarks>
    /// Rising with size: see <see cref="GrowthCostDoublingArea"/>. A plant whose square can't pay for
    /// a step of growth stops growing for good, so how much nourishment there is sets how big plants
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
    /// How much nourishment a plant gives back to the square under it as it dies, per unit of its
    /// area, spread over its dying.
    /// </summary>
    [Rule("Nourishment")]
    public float DyingNourishmentPerArea { get; set; } = 1;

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

    // Founding: the world starts empty, and is nourished in drops until thickets grow that can feed
    // the founders, who are spawned into them a batch at a time until there have been enough.

    /// <summary>
    /// How many sabpoles the world has to reach before it stops founding them and dropping
    /// nourishment, and is left to itself.
    /// </summary>
    [Rule("Founders and drops")]
    public int StartingPopulation { get; set; } = 30;

    /// <summary>
    /// How few sabpoles there have to be for drops of nourishment to start again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    [Rule("Founders and drops")]
    public int RenourishingPopulation { get; set; } = 15;

    /// <summary>
    /// How few sabpoles there have to be for founders to start being spawned again, until there are
    /// <see cref="StartingPopulation"/> again.
    /// </summary>
    [Rule("Founders and drops")]
    public int RefoundingPopulation { get; set; } = 10;

    /// <summary>
    /// Whether drops of nourishment and founders fade out as the population grows, and back in as it shrinks,
    /// rather than stopping and starting at <see cref="StartingPopulation"/>,
    /// <see cref="RenourishingPopulation"/> and <see cref="RefoundingPopulation"/>.
    /// </summary>
    /// <remarks>
    /// They come at their full rate up to one population and not at all from another, and in between slow
    /// down evenly from the one to the other.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundingFades { get; set; }

    /// <summary>
    /// The most sabpoles there can be for founders to come at their full rate, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int FullFoundingPopulation { get; set; } = 20;

    /// <summary>
    /// How many sabpoles there have to be for no founders to come at all, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int NoFoundingPopulation { get; set; } = 80;

    /// <summary>
    /// The most sabpoles there can be for drops of nourishment to come at their full rate, if
    /// <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int FullDroppingPopulation { get; set; } = 30;

    /// <summary>
    /// How many sabpoles there have to be for no nourishment to drop at all, if <see cref="FoundingFades"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public int NoDroppingPopulation { get; set; } = 120;

    /// <summary>
    /// How many founders are spawned into a thicket at once.
    /// </summary>
    [Rule("Founders and drops")]
    public int FounderBatch { get; set; } = 5;

    /// <summary>
    /// How long, at least, between batches of founders, in seconds.
    /// </summary>
    [Rule("Founders and drops")]
    public float FounderBatchInterval { get; set; } = 15;

    /// <summary>
    /// How much fresh plant area there has to be within <see cref="ThicketReach"/> of somewhere for
    /// it to count as a thicket that can feed a batch of founders. A dying plant counts for its area
    /// times how fresh it still is.
    /// </summary>
    [Rule("Founders and drops")]
    public float ThicketArea { get; set; } = 60;

    /// <summary>
    /// Whether founders are spawned into the best thicket there is, rather than into any of them,
    /// picked at random.
    /// </summary>
    /// <remarks>
    /// The best stays the best for a while, so batches tend to land in the same place.
    /// </remarks>
    [Rule("Founders and drops")]
    public bool FoundersPickBestThicket { get; set; } = true;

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
    public float FounderClearance { get; set; } = 50;

    // Satisfaction: see Sabpole.Satisfaction. What's felt adds up, to no more than 1 either way.

    /// <summary>
    /// Whether what satisfies a sabpole is the same for all of them, as the rest of these settings say, rather than whatever its brain
    /// has evolved to be satisfied by.
    /// </summary>
    /// <remarks>
    /// While it's on, whatever is in a brain only for satisfaction does nothing, costs nothing and can't evolve, and new founders don't
    /// have any. But those that already have some still pass it on, in case this is turned off again.
    /// </remarks>
    [Rule(RuleAttribute.Unused)]
    public bool HardcodedSatisfaction { get; set; } = true;

    /// <summary>
    /// How good eating as fast as it can feels, if satisfaction is hardcoded. Eating more slowly feels proportionally less good.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float EatingSatisfaction { get; set; } = 0.3f;

    /// <summary>
    /// How good it feels to get to where there's something it could eat, from where there wasn't, if satisfaction is hardcoded, fading
    /// afterwards. It doesn't matter whether it eats: it might be too full, or not willing to.
    /// </summary>
    /// <remarks>
    /// Only getting there, because if being there felt good, leaving would feel bad next to that.
    /// </remarks>
    [Rule("Satisfaction", Max = 1)]
    public float ReachingFoodSatisfaction { get; set; } = 0.2f;

    /// <summary>
    /// How bad starving feels, if satisfaction is hardcoded: this much with no energy left, and nothing at <see cref="StarvingBelow"/>.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float StarvingDissatisfaction { get; set; } = 0.6f;

    /// <summary>
    /// How full of energy a sabpole has to be not to feel as if it's starving, as a fraction, if satisfaction is hardcoded.
    /// </summary>
    [Rule("Satisfaction", Min = 0.01f, Max = 1)]
    public float StarvingBelow { get; set; } = 0.25f;

    /// <summary>
    /// How good mating that works feels, if satisfaction is hardcoded, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float MatingSatisfaction { get; set; } = 1;

    /// <summary>
    /// How bad trying to mate feels when nothing comes of it, if satisfaction is hardcoded, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float FailedMatingDissatisfaction { get; set; } = 0.1f;

    /// <summary>
    /// How good giving birth feels, if satisfaction is hardcoded, fading afterwards.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float BirthSatisfaction { get; set; } = 1;

    /// <summary>
    /// How good it feels to have a child growing at full speed inside, if satisfaction is hardcoded. One growing more slowly
    /// feels proportionally less good.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float PregnancySatisfaction { get; set; } = 0.2f;

    /// <summary>
    /// How bad it feels when a child isn't growing at all because there isn't the energy for it, if satisfaction is hardcoded. One
    /// that's only slowed down feels proportionally less bad.
    /// </summary>
    [Rule("Satisfaction", Max = 1)]
    public float StalledPregnancyDissatisfaction { get; set; } = 0.3f;

    // Balancing: see Balancing. There's none unless a world's rules say so.

    /// <summary>
    /// How hard to push a population back towards being in range, by making energy scarcer when it's heading for too many
    /// sabpoles and more plentiful when it's heading for too few. At 0, not at all. At 1, energy is half as plentiful when
    /// it's heading for twice too many, and at 2, a quarter.
    /// </summary>
    [Rule("Balancing the population", Max = 10)]
    public float BalancingStrength { get; set; }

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
    public int BalancingLeastPopulation { get; set; } = 250;

    /// <summary>
    /// The most sabpoles that count as in range, for <see cref="BalancingStrength"/>.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public int BalancingMostPopulation { get; set; } = 400;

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
    /// takes to double what everything costs while it's heading for twice too many sabpoles, or halve it for half as many as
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
    /// measured as <see cref="BalancingBuildUpTime"/> is: the time it takes to double or halve what everything costs while the population is heading
    /// for twice too many or half as many as there should be.
    /// </summary>
    /// <remarks>
    /// Shorter than that, since pulling opposite ways most likely means that a boom or a crash has started.
    /// </remarks>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingEasingOffTime { get; set; } = 300;

    /// <summary>
    /// The most that balancing can do: how many times scarcer or more plentiful it can make energy.
    /// </summary>
    [Rule("Balancing the population", Min = 1)]
    public float BalancingLimit { get; set; } = 10;

    // Currents: see Currents. There are none unless a world's rules say so.

    /// <summary>
    /// How fast the steady part of the current flows, the same everywhere, in world units per second.
    /// </summary>
    [Rule("Currents")]
    public float CurrentSpeed { get; set; }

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
    public float CurrentVariation { get; set; }

    /// <summary>
    /// About how long the varying part of the current takes to change completely, in seconds.
    /// </summary>
    [Rule("Currents", Min = 0.01f)]
    public float CurrentPeriod { get; set; } = 120;

    /// <summary>
    /// The most mass, which is to say body area, that the current carries along at its full speed.
    /// Anything heavier drifts more slowly in inverse proportion.
    /// </summary>
    [Rule("Currents")]
    public float CurrentMass { get; set; } = 3;

    /// <summary>
    /// How much plants block the current where they grow: the fraction of its speed it loses is this times the fraction of
    /// the ground they cover there. At 1, water over ground that's a quarter covered is a quarter slower. At 0, they don't
    /// block it at all.
    /// </summary>
    /// <remarks>
    /// So sabpoles aren't swept off food as easily.
    /// </remarks>
    [Rule("Currents")]
    public float PlantBlocking { get; set; } = 1;

    // Each drop of nourishment is different: how long until the next, how much it leaves and how far it
    // reaches are each picked evenly between a least and a most. The same for both is no variety.

    /// <summary>
    /// The least time, in seconds, from one drop of nourishment landing somewhere at random to the
    /// next, while the world is dropping. The first lands at once.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinInterval { get; set; } = 12;

    /// <summary>
    /// The most time from one drop of nourishment to the next: see
    /// <see cref="NourishmentDropMinInterval"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxInterval { get; set; } = 12;

    /// <summary>
    /// The least nourishment a drop leaves in the square it's centred on. Squares round it get less,
    /// as a bell curve.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMinPeak { get; set; } = 15;

    /// <summary>
    /// The most nourishment a drop leaves in the square it's centred on: see
    /// <see cref="NourishmentDropMinPeak"/>.
    /// </summary>
    [Rule("Founders and drops")]
    public float NourishmentDropMaxPeak { get; set; } = 15;

    /// <summary>
    /// The least far a drop of nourishment reaches: the standard deviation of its bell curve, in world
    /// units.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMinSpread { get; set; } = 25;

    /// <summary>
    /// The furthest a drop of nourishment reaches: see <see cref="NourishmentDropMinSpread"/>.
    /// </summary>
    [Rule("Founders and drops", Min = 0.1f)]
    public float NourishmentDropMaxSpread { get; set; } = 25;
}
