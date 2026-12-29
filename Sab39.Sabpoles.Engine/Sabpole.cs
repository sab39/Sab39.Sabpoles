using System.Numerics;

using Sab39.Core.Components;
using Sab39.Sabpoles.Engine.Brains;
using Sab39.Sabpoles.Engine.Saving;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One creature: what it inherited, and the state it is in.
/// </summary>
/// <remarks>
/// Round as far as bumping into things is concerned; the tadpole shape is only in how it is drawn.
///
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class Sabpole(World world, Anatomy anatomy, float radius, float energy) : SabpolesObjectBase
{
    /// <summary>
    /// The world it's in, for its rules and random numbers.
    /// </summary>
    public World World { get; } = world;

    public Anatomy Anatomy { get; } = anatomy;

    public float Radius { get; private set => this.SetProperty(ref field, value); } = radius;

    public float Area => Growth.Area(Radius);

    /// <summary>
    /// How much of its full-grown area it has.
    /// </summary>
    public float GrownFraction => Area / Growth.Area(Anatomy.AdultRadius);

    /// <summary>
    /// How heavy it is, for bouncing off others and drifting: its area, and more the more energy it can hold for that.
    /// </summary>
    public float Mass => Area * density;

    /// <summary>
    /// How many times as heavy as usual it is for its size, which is how many times harder it is to get moving, stop and turn.
    /// </summary>
    private float density => Anatomy.Density(World);

    /// <summary>
    /// Its place in the order sabpoles came into the world, which tells any two apart the same way
    /// every run.
    /// </summary>
    public long Serial { get; internal set; }

    /// <summary>
    /// What it's called in a saved world, and stays called in any world it's put into: see
    /// <see cref="SabpoleIds"/>. Empty until it comes into a world.
    /// </summary>
    public string Id { get; internal set; } = "";

    /// <summary>
    /// How saturated its colour is, from 0 to 1: its energy as a fraction of capacity, so it greys
    /// as it starves - and fades from other eyes too.
    /// </summary>
    public float Saturation => EnergyFraction;

    public float Energy { get; private set => this.SetProperty(ref field, value); } = energy;

    /// <summary>
    /// How much energy it can hold, which grows as it does, and as any child it's carrying does.
    /// </summary>
    public float Capacity => (World.Rules.EnergyPerArea * Anatomy.EnergyStorage * Area) + (Pregnancy?.ExtraCapacity ?? 0);

    /// <summary>
    /// Energy as a fraction of capacity, from 0 to 1.
    /// </summary>
    public float EnergyFraction => float.Clamp(Energy / Capacity, 0, 1);

    public bool IsDead => Energy <= 0;

    /// <summary>
    /// How long it has been alive, in seconds, from birth.
    /// </summary>
    public float Age { get; private set; }

    /// <summary>
    /// What aging has done to it so far: every cost it pays is multiplied by this, and everything it
    /// does is divided by it.
    /// </summary>
    /// <remarks>
    /// 1 at birth, growing exponentially with <see cref="Wear"/>.
    /// </remarks>
    public float Aging => float.Exp(Wear);

    /// <summary>
    /// How worn out it is, by everything it has spent energy on and by time: 0 at birth, 1 more for every
    /// <see cref="FixedForNow.AgingEnergy"/> per unit of its body area at the time, and
    /// <see cref="FixedForNow.AgingPerHour"/> more every hour. So one that hardly exerts itself ages more
    /// slowly, but it still ages if the world has any of the second.
    /// </summary>
    public float Wear => (this.spentPerArea / World.FixedForNow.AgingEnergy) + (World.FixedForNow.AgingPerHour * Age / 3600);

    /// <summary>
    /// How much energy it has spent in its life, per unit of its body area at the time. Before aging
    /// made it dearer, so that aging doesn't make it age faster.
    /// </summary>
    private float spentPerArea;

    /// <summary>
    /// How many times what something costs it really pays: more as it ages, and less the more plentiful energy is
    /// (<see cref="World.EnergyMultiplier"/>).
    /// </summary>
    private float costFactor => Aging / World.EnergyMultiplier;

    /// <summary>
    /// How effective what it does is, after aging: 1 at birth, falling towards 0.
    /// </summary>
    public float Effectiveness => 1 / Aging;

    /// <summary>
    /// How much plant it is overlapping, as a fraction of its own area, up to 1, as of the last
    /// time it was fed.
    /// </summary>
    public float FoodOverlap { get; private set; }

    /// <summary>
    /// Whether there's anything it could eat where it is, even if it's too full or isn't willing to.
    /// </summary>
    private bool canEat => FoodOverlap > 0;

    public Pregnancy? Pregnancy { get; private set => this.SetProperty(ref field, value); }

    /// <summary>
    /// How long until it can try to father again, in seconds.
    /// </summary>
    public float FatheringCooldown { get; private set; }

    /// <summary>
    /// How long until it can try to mother again, in seconds.
    /// </summary>
    public float MotheringCooldown { get; private set; }

    /// <summary>
    /// The brain it was born with, as it is now.
    /// </summary>
    public Brain Brain { get; } = new(world, anatomy.Phenotype.Body);

    /// <summary>
    /// What each eye's rods and cones saw the last time the brain looked, in the order of
    /// <see cref="Anatomy.Sensors"/>: see <see cref="Vision"/>.
    /// </summary>
    private readonly float[] sights = new float[anatomy.Sensors.Length];

    /// <summary>
    /// How much an eye saw the last time the brain looked, its rods and cones together.
    /// </summary>
    public float SeenBy(Eye eye) => eye.Sensors.Sum(sensor => Brain[sensor]);

    /// <summary>
    /// Time owed to thinking that hasn't added up to a whole brain step yet, in seconds.
    /// </summary>
    private float thinkingDue;

    /// <summary>
    /// Steps the brain as many times as <paramref name="seconds"/> has room for, at the fixed
    /// thinking rate, looking before each step and learning after it.
    /// </summary>
    public void Think(float seconds, WorldGrid grid)
    {
        var stepLength = 1 / World.FixedForNow.BrainStepsPerSecond;

        var sensors = Anatomy.Sensors;

        this.thinkingDue += seconds;
        while (this.thinkingDue >= stepLength)
        {
            Vision.See(this, Rotation, grid, this.sights);
            for (var i = 0; i < sensors.Length; i++) Brain.SetInput(sensors[i], this.sights[i]);

            Brain.SetInput(EnergyReceptor.UniqueId, (2 * EnergyFraction) - 1);
            Brain.SetInput(PlantsReceptor.UniqueId, (2 * FoodOverlap) - 1);
            Brain.SetInput(NourishmentReceptor.UniqueId, TowardsNourishment(grid));
            Brain.SetInput(MatingReceptor.UniqueId, this.matingFeeling);
            Brain.SetInput(PregnancyReceptor.UniqueId, Pregnancy?.Grown ?? 0);
            Brain.SetInput(SpeedReceptor.UniqueId, 1 - float.Exp(-Velocity.Length() / World.FixedForNow.NoticeableSpeed));
            Brain.SetInput(TurningSpeedReceptor.UniqueId, World.Rules.MaxTurnSpeed > 0 ? float.Clamp(AngularVelocity / World.Rules.MaxTurnSpeed, -1, 1) : 0);
            Brain.SetInput(BumpReceptor.UniqueId, this.bump);
            Brain.SetInput(EatingReceptor.UniqueId, this.eating);
            Brain.SetInput(AdvanceReceptor.UniqueId, this.advance);

            Brain.Step();
            Brain.Learn(Satisfaction, Effectiveness);
            this.thinkingDue -= stepLength;
        }
    }

    /// <summary>
    /// What <see cref="NourishmentReceptor"/> reads.
    /// </summary>
    private float TowardsNourishment(WorldGrid grid)
    {
        var gradient = grid.NourishmentGradient(Position);
        if (gradient == Vector2.Zero) return 0;

        return float.Ieee754Remainder(float.Atan2(gradient.Y, gradient.X) - Rotation, float.Tau) / float.Pi;
    }

    /// <summary>
    /// How hard it is swimming forward, from 0 to 1.
    /// </summary>
    public float Thrust => float.Max(0, Brain[ThrustEffector.UniqueId]);

    /// <summary>
    /// How fast it wants to turn, from -1 to 1 as a fraction of <see cref="WorldRules.MaxTurnSpeed"/>:
    /// positive is clockwise on screen.
    /// </summary>
    public float Turn => Brain[TurnEffector.UniqueId];

    /// <summary>
    /// How hard its thrust is pushing it forward, in world units per second squared: thrust, times
    /// how strong its muscles are, weakened by age, and less the heavier it is for its size.
    /// </summary>
    public float SwimAcceleration => Thrust * Anatomy.MuscleStrength * World.Rules.MaxSwimAcceleration * Effectiveness / density;

    /// <summary>
    /// How it's moving after holding still for <paramref name="seconds"/>, if it's trying to: slowed over
    /// the ground, whatever set it moving, be that the current or bouncing off another, as hard as its tail and
    /// fins can manage between them, weakened by age.
    /// </summary>
    /// <remarks>
    /// Never past stopping, and it only pays for as much as that took, or for a little of what it was trying to do
    /// if that's more. The tail does it first, being cheaper, and the fins only what the tail isn't strong enough
    /// to.
    /// </remarks>
    public Vector2 Hold(Vector2 velocity, float seconds)
    {
        HoldEffort = 0;

        // As hard as they could push if age didn't weaken them, which is what they're charged by.
        var tail = Anatomy.TailLength * World.Rules.TailStopping;
        var fins = Anatomy.MuscleStrength * World.Rules.FinStopping;
        var trying = Holding * (tail + fins);
        if (trying <= 0) return velocity;

        var speed = velocity.Length();
        var weakened = Effectiveness * seconds / density;
        var slowed = float.Min(speed, trying * weakened);

        var push = float.Max(slowed / weakened, trying * World.Rules.LeastStoppingEffort);
        var byTail = float.Min(push, tail);
        HoldEffort = (((push - byTail) * muscleCost) + (byTail * World.Rules.TailStoppingCostFraction * tailCost)) / World.Rules.MaxSwimAcceleration;

        return speed > 0 ? velocity * (1 - (slowed / speed)) : velocity;
    }

    /// <summary>
    /// How hard it's trying to hold still, from 0 to 1: its thrust output when that's negative.
    /// </summary>
    public float Holding => float.Max(0, -Brain[ThrustEffector.UniqueId]);

    // How many times dearer using its muscles and its tail is for how strong and how long they are.
    private float muscleCost => SuperLinear.PerUse(Anatomy.MuscleStrength, World.Rules.SteepMuscles);
    private float tailCost => SuperLinear.PerUse(Anatomy.TailLength, World.Rules.SteepTail);

    /// <summary>
    /// How hard it last worked to hold still: what it's charged on, as swimming is on <see cref="Thrust"/> times
    /// muscle strength, with what stronger muscles and a longer tail add to that included.
    /// </summary>
    public float HoldEffort { get; private set; }

    /// <summary>
    /// How hard it deliberately pushes its turning, in radians per second squared, when it is
    /// turning at <paramref name="turnSpeed"/>: enough to reach the speed <see cref="Turn"/> asks for
    /// within <see cref="WorldRules.TurnResponseTime"/>, and to hold it against the water's drag,
    /// but no harder than its tail allows, weakened by age and by how heavy it is for its size.
    /// </summary>
    /// <remarks>
    /// So asking for the speed it's already turning at takes only what holding it costs, and asking
    /// not to turn at all brings it to a stop rather than swinging it past.
    /// </remarks>
    public float PushTurning(float turnSpeed)
    {
        var wanted = Turn * World.Rules.MaxTurnSpeed;
        var push = ((wanted - turnSpeed) / World.Rules.TurnResponseTime) + (turnSpeed * World.Rules.TurnDrag);
        var most = Anatomy.TailLength * World.Rules.MaxTurnAcceleration * Effectiveness / density;

        return TurnPush = float.Clamp(push, -most, most);
    }

    /// <summary>
    /// How hard it last pushed its turning, in radians per second squared. What turning is charged
    /// on is this and how heavy it is for its size.
    /// </summary>
    public float TurnPush { get; private set; }

    /// <summary>
    /// How strongly its tail turns it to face the way it is moving, per unit of sideways speed:
    /// longer tails more, as a side effect of being better for turning deliberately.
    /// </summary>
    /// <remarks>
    /// Not weakened by age: it's the water dragging on the tail, not anything the sabpole does.
    /// </remarks>
    public float TailStability => Anatomy.TailLength * World.Rules.TailStabilityPerLength;

    /// <summary>
    /// How satisfied it is, from -1 to 1, before it's compared with usual: what learning runs on. It goes by the same things for every sabpole. Eating, getting to where it could, mating, giving birth and having a child growing
    /// inside feel good. Starving, failing to mate, and not having the energy for the child to grow feel bad.
    /// </summary>
    public float Satisfaction
    {
        get
        {
            var rules = World.Rules;

            var mating = this.matingFeeling * (this.matingFeeling > 0 ? rules.MatingSatisfaction : rules.FailedMatingDissatisfaction);
            var starving = float.Max(0, 1 - (EnergyFraction / rules.StarvingBelow));

            var pregnancy = 0f;
            if (Pregnancy is { } child)
            {
                var pace = child.Pace(Energy, costFactor);
                pregnancy = (pace * rules.PregnancySatisfaction) - ((1 - pace) * rules.StalledPregnancyDissatisfaction);
            }

            var total = (this.eating * rules.EatingSatisfaction)
                + (this.reachingFood * rules.ReachingFoodSatisfaction)
                + (this.birthFeeling * rules.BirthSatisfaction)
                + mating
                + pregnancy
                - (starving * rules.StarvingDissatisfaction);

            return float.Clamp(total, -1, 1);
        }
    }

    // What it senses or feels of things that have just happened: 1 at the time, fading to 0 over FixedForNow.EventMemory.
    private float bump;
    private float advance;
    private float reachingFood;
    private float birthFeeling;

    /// <summary>
    /// How fast it's eating, from 0 to 1 for as fast as it could if it were young: what <see cref="EatingReceptor"/> reads.
    /// </summary>
    private float eating;

    /// <summary>
    /// Another sabpole has just bumped into it, or it into them.
    /// </summary>
    internal void NoteBump() => this.bump = 1;

    /// <summary>
    /// Another sabpole has just tried to mate with it, and nothing came of it.
    /// </summary>
    internal void NoteAdvance() => this.advance = 1;

    // Every willingness is an output from -1 to 1 read as 0 to 1, so an output at rest is an
    // average 0.5.
    private float Willingness(OrganId effector) => (Brain[effector] + 1) / 2;

    public float WillingnessToFather => Willingness(FatherEffector.UniqueId);
    public float WillingnessToMother => Willingness(MotherEffector.UniqueId);

    public float WillingnessToEat => Willingness(EatEffector.UniqueId);

    /// <summary>
    /// Whether it gives birth now: once the child is as big as it's meant to be born.
    /// </summary>
    public bool IsDueToGiveBirth => Pregnancy is { IsComplete: true };

    /// <summary>
    /// Whether it's full grown: within <see cref="FixedForNow.AdulthoodFraction"/> of its adult
    /// size, since growth only ever approaches it. Nothing mates before then.
    /// </summary>
    public bool IsAdult => Radius >= Anatomy.AdultRadius * World.FixedForNow.AdulthoodFraction;

    /// <summary>
    /// Whether it can try to father now: grown, not cooling down from the last try or a birth, and
    /// not pregnant.
    /// </summary>
    public bool CanTryToFather => IsAdult && FatheringCooldown <= 0 && Pregnancy is null;

    /// <summary>
    /// Whether it can try to mother now: grown, not cooling down from the last try or a birth, and
    /// not pregnant.
    /// </summary>
    public bool CanTryToMother => IsAdult && MotheringCooldown <= 0 && Pregnancy is null;

    /// <summary>
    /// Whether it can try to mate in either role now.
    /// </summary>
    public bool CanTryToMate => CanTryToFather || CanTryToMother;

    /// <summary>
    /// How many other living sabpoles it isn't genetically compatible with: not more likely than
    /// not to be fertile together. Refreshed now and then rather than kept exact.
    /// </summary>
    public int IncompatibleCount { get; internal set => this.SetProperty(ref field, value); }

    /// <summary>
    /// How ready it is to father on contact, which is just the chance that it tries: how willing it is times
    /// how full of energy it is, or 0 while it can't try at all, during the cooldown or while pregnant.
    /// </summary>
    public float ReadinessToFather => CanTryToFather ? WillingnessToFather * EnergyFraction : 0;

    /// <summary>
    /// How ready it is to mother on contact, as for <see cref="ReadinessToFather"/>.
    /// </summary>
    public float ReadinessToMother => CanTryToMother ? WillingnessToMother * EnergyFraction : 0;

    /// <summary>
    /// How it feels about mating, from -1 to 1: 1 the moment it works and -1 the moment it fails, fading to
    /// nothing. What <see cref="MatingReceptor"/> reads.
    /// </summary>
    private float matingFeeling;

    /// <summary>
    /// Lives for <paramref name="seconds"/>: ages, pays for staying alive, its brain and swimming,
    /// grows, and carries any child.
    /// </summary>
    /// <remarks>
    /// Growth slows in proportion to how full of energy it is, so a hungry sabpole grows slowly until it eats
    /// rather than spending the last of its energy on getting bigger.
    ///
    /// Only being alive costs almost nothing, a little more with a longer tail, with more efficient
    /// eating and with an eye, all being more body to keep, and a lot more with several eyes. The rest is for
    /// exertion. Swimming is charged on effort times muscle strength, so stronger muscles cost more to use, and
    /// holding still and turning on how hard it pushes. All of those cost a little more the more willing it is to mate, so
    /// being willing costs nothing while it isn't doing anything.
    ///
    /// Its brain is charged on how many neurons and connections it has, whatever they're doing. That doesn't go by how big a sabpole
    /// it is, only by how nearly full grown, so that it takes the same share of what it can hold all its life.
    ///
    /// The more there is of anything, the more each bit of it costs: see <see cref="SuperLinear"/>. Every cost is
    /// multiplied by <see cref="Aging"/>, and adds to it.
    /// </remarks>
    public void Live(float seconds)
    {
        Age += seconds;
        FinPhase = (FinPhase + (float.Tau * FinBeatsPerSecond * Thrust * seconds)) % float.Tau;

        var perAreaSecond = Area * seconds;

        var swimming = World.Rules.SwimmingCostPerArea * ((Thrust * Anatomy.MuscleStrength * muscleCost) + HoldEffort) * perAreaSecond;
        var turning = World.Rules.TurnCostPerArea * tailCost * (float.Abs(TurnPush) * density / World.Rules.MaxTurnAcceleration) * perAreaSecond;
        var willingness = (WillingnessToFather + WillingnessToMother) / 2;

        Pay(EnergyUse.Upkeep, UpkeepPerArea(World, Anatomy, WillingnessToEat) * perAreaSecond);
        Pay(EnergyUse.Brain, BrainCost(World, Anatomy) * GrownFraction * seconds);
        Pay(EnergyUse.Swimming, swimming);
        Pay(EnergyUse.Turning, turning);
        Pay(EnergyUse.Mating, World.Rules.MatingWillingnessCost * willingness * (swimming + turning));

        var grown = Growth.Grow(Radius, Anatomy, seconds * EnergyFraction);
        var growthCost = Growth.Cost(World, Radius, grown);
        if (growthCost * costFactor < Energy)
        {
            Pay(EnergyUse.Growth, growthCost);
            Radius = grown;
        }

        if (Pregnancy is { } pregnancy) Pay(EnergyUse.Pregnancy, pregnancy.Advance(seconds, Energy, costFactor));

        FatheringCooldown = float.Max(0, FatheringCooldown - seconds);
        MotheringCooldown = float.Max(0, MotheringCooldown - seconds);
        this.matingFeeling *= float.Exp(-seconds / World.FixedForNow.MatingFeelingMemory);

        var lasting = float.Exp(-seconds / World.FixedForNow.EventMemory);
        this.bump *= lasting;
        this.advance *= lasting;
        this.reachingFood *= lasting;
        this.birthFeeling *= lasting;

        Mothering?.Advance(seconds);
        FatheredBy?.Advance(seconds);
        UnpairedFathering?.Advance(seconds);
    }

    /// <summary>
    /// What staying alive costs a sabpole with these genes, per unit of body area per second,
    /// before aging: metabolism, plus its tail, being able to eat and its eyes, all being more body to
    /// keep. Not its brain, which doesn't go by area: see <see cref="BrainCost"/>.
    /// </summary>
    /// <param name="world">The world it's in.</param>
    /// <param name="anatomy">Its genes.</param>
    /// <param name="willingnessToEat">
    /// How willing it is to eat, from 0 to 1. The less it is, the less being able to costs, though never nothing.
    /// </param>
    public static float UpkeepPerArea(World world, Anatomy anatomy, float willingnessToEat)
    {
        var rules = world.Rules;
        var eating = rules.EatingUpkeep * SuperLinear.Of(anatomy.EatingEfficiency, rules.SteepEating) * float.Lerp(rules.LeastEatingUpkeep, 1, willingnessToEat);

        return (rules.RestingCostPerArea * (1 + eating + (rules.EyeUpkeep * anatomy.EyeBurden(world))))
            + (rules.TailUpkeepPerArea * SuperLinear.Of(anatomy.TailLength, rules.SteepTail));
    }

    /// <summary>
    /// What having its brain costs a full-grown sabpole with these genes, per second, before aging, whatever its brain is doing.
    /// </summary>
    public static float BrainCost(World world, Anatomy anatomy)
    {
        return (world.Rules.NeuronCost * SuperLinear.Of(anatomy.NeuronCount, world.Rules.SteepNeurons))
            + (world.Rules.ConnectionCost * SuperLinear.Of(anatomy.ConnectionCount, world.Rules.SteepConnections));
    }

    /// <summary>
    /// What a sabpole with these genes could spend on exerting itself, per unit of body area per second,
    /// before aging: swimming and turning as hard as it can.
    /// </summary>
    /// <remarks>
    /// Only for what carrying one costs its mother.
    /// </remarks>
    public static float FullExertionPerArea(World world, Anatomy anatomy)
        => (world.Rules.SwimmingCostPerArea * SuperLinear.Of(anatomy.MuscleStrength, world.Rules.SteepMuscles))
            + (world.Rules.TurnCostPerArea * SuperLinear.Of(anatomy.TailLength, world.Rules.SteepTail));

    /// <summary>
    /// Where its fins are in their beat, in radians, for drawing them flapping. It advances faster
    /// the harder it thrusts, and stops when it doesn't. Nothing in the simulation reads it.
    /// </summary>
    public float FinPhase { get; private set; }

    /// <summary>
    /// How many times a second the fins beat at full thrust.
    /// </summary>
    private const float FinBeatsPerSecond = 3;

    /// <summary>
    /// Pays a cost, made dearer by aging and cheaper by how plentiful energy is, and notes what it was for. Only the
    /// cost itself counts towards aging.
    /// </summary>
    private void Pay(EnergyUse use, float cost)
    {
        var paid = cost * costFactor;
        Energy -= paid;
        this.spent[(int)use] += paid;
        this.spentPerArea += cost / Area;
    }

    /// <summary>
    /// What it has spent energy on.
    /// </summary>
    public enum EnergyUse { Upkeep, Brain, Swimming, Turning, Growth, Pregnancy, Mating, Birth }

    private readonly float[] spent = new float[Enum.GetValues<EnergyUse>().Length];

    /// <summary>
    /// How much energy it has spent on each thing in its life so far. Nothing in the simulation
    /// reads it: it's for watching.
    /// </summary>
    public float Spent(EnergyUse use) => this.spent[(int)use];

    /// <summary>
    /// How much energy it has got from eating in its life so far.
    /// </summary>
    public float Eaten { get; private set; }

    // More that's only for watching.

    /// <summary>
    /// How many children it's given birth to.
    /// </summary>
    public int Mothered { get; private set; }

    /// <summary>
    /// How many children have been conceived with it as the father, whether or not they've been born.
    /// </summary>
    public int Fathered { get; internal set; }

    /// <summary>
    /// Whether giving birth killed it.
    /// </summary>
    public bool DiedGivingBirth { get; private set; }

    /// <summary>
    /// How much energy it started its life with.
    /// </summary>
    public float StartingEnergy { get; private init; } = energy;

    /// <summary>
    /// Eats from the plants it is touching for <paramref name="seconds"/>, and notes how much plant
    /// it is overlapping.
    /// </summary>
    /// <remarks>
    /// It eats whenever it touches food, wants to and isn't full. Its eating efficiency, weakened by age,
    /// is how much plant area it can take per second at full willingness, and proportionally less at
    /// less, taken from the plants in turn. It never takes more than it has room for.
    ///
    /// A dying plant is worth less, in proportion to how fresh it still is, though it takes as long
    /// to eat.
    /// </remarks>
    /// <returns>How much plant area it ate.</returns>
    public float Feed(IReadOnlyList<Plant> touching, float seconds)
    {
        var couldEat = canEat;
        FoodOverlap = float.Min(1, touching.Sum(plant => Overlap(plant) * plant.Freshness) / Area);
        if (canEat && !couldEat) this.reachingFood = 1;

        this.eating = 0;
        if (touching.Count == 0) return 0;

        var appetite = Anatomy.EatingEfficiency * WillingnessToEat * Effectiveness * seconds;
        var total = 0f;

        foreach (var plant in touching)
        {
            var room = (Capacity - Energy) / (World.Rules.PlantEnergyPerArea * plant.Freshness);
            var eaten = plant.Shrink(float.Min(appetite, room));
            appetite -= eaten;
            total += eaten;

            var gained = float.Min(Capacity - Energy, eaten * World.Rules.PlantEnergyPerArea * plant.Freshness);
            Energy += gained;
            Eaten += gained;

            if (appetite <= 0 || Energy >= Capacity) break;
        }

        this.eating = float.Min(1, total / (Anatomy.EatingEfficiency * seconds));

        return total;
    }

    /// <summary>
    /// The area this sabpole's circle and a plant's have in common.
    /// </summary>
    private float Overlap(Plant plant)
    {
        var distance = SabpolesSpace.Offset(Position, plant.Position).Length();
        var (r, p) = (Radius, plant.Radius);

        if (distance >= r + p) return 0;
        if (distance <= float.Abs(r - p)) return Growth.Area(float.Min(r, p));

        // The two circular segments either side of the chord the circles cross at. The cosines are
        // clamped because rounding can take them just past ±1 when the circles barely touch or one
        // is barely inside the other, and the arccosine of that is NaN, which would poison the
        // whole brain through the food input.
        var rAngle = float.Acos(float.Clamp(((distance * distance) + (r * r) - (p * p)) / (2 * distance * r), -1, 1));
        var pAngle = float.Acos(float.Clamp(((distance * distance) + (p * p) - (r * r)) / (2 * distance * p), -1, 1));

        return (r * r * (rAngle - (float.Sin(2 * rAngle) / 2))) + (p * p * (pAngle - (float.Sin(2 * pAngle) / 2)));
    }


    /// <summary>
    /// Takes in what it decided about mating and what came of it. If it tried, it pays once, whichever roles
    /// it tried, much less if nothing came of it, and feels good or bad about it.
    /// </summary>
    /// <remarks>
    /// Either way it waits before deciding again about each role, longer after trying to father. Two that
    /// are jostling touch many times a second, so without the wait even a small chance would soon come up.
    /// If it conceived, pregnancy and then birth keep it from mothering for longer.
    /// </remarks>
    internal void NoteDecision(Mating.State state, bool worked)
    {
        FatheringCooldown = float.Max(FatheringCooldown, state.TriesToFather ? World.FixedForNow.FatheringCooldown : World.FixedForNow.MatingDecisionInterval);
        MotheringCooldown = float.Max(MotheringCooldown, World.FixedForNow.MatingDecisionInterval);

        if (!state.Tries) return;

        Pay(EnergyUse.Mating, (worked ? World.Rules.MatingCostFraction : World.Rules.FailedMatingCostFraction) * Capacity);
        this.matingFeeling = worked ? 1 : -1;
    }

    // The signs of trying to mate, kept only to be shown. Paired signals both show in the mother,
    // so they move and turn with her; an unpaired try at fathering is left in the world.

    /// <summary>
    /// The last time it tried to mother, towards the partner it tried with.
    /// </summary>
    public MatingSignal? Mothering { get; private set; }

    /// <summary>
    /// The last time a partner it was paired with tried to father with it, from the side the
    /// partner was on.
    /// </summary>
    public MatingSignal? FatheredBy { get; private set; }

    /// <summary>
    /// The last time it tried to father without a partner willing to mother.
    /// </summary>
    public UnpairedFatheringSignal? UnpairedFathering { get; private set; }

    public void SignalMothering(Sabpole partner) => Mothering = new(LocalAngleTowards(partner), Anatomy.Hue);

    public void SignalFatheredBy(Sabpole father) => FatheredBy = new(LocalAngleTowards(father), father.Anatomy.Hue);

    public void SignalUnpairedFathering(Sabpole partner)
    {
        var offset = SabpolesSpace.Offset(Position, partner.Position);
        var direction = offset.LengthSquared() > 0 ? Vector2.Normalize(offset) : Vector2.UnitX;

        UnpairedFathering = new(Position + (direction * Radius * 0.9f), direction, Radius);
    }

    /// <summary>
    /// The direction of <paramref name="other"/> relative to the way this one is facing.
    /// </summary>
    private float LocalAngleTowards(Sabpole other)
    {
        var offset = SabpolesSpace.Offset(Position, other.Position);
        return float.Atan2(offset.Y, offset.X) - Rotation;
    }

    /// <param name="child">Who the child will be.</param>
    /// <param name="distance">How different the child is from its mother: see <see cref="Anatomy.DistanceTo"/>.</param>
    public void Conceive(Anatomy child, float distance) => Pregnancy = new(World, child, distance);

    /// <summary>
    /// The child, as big as it grew, with the energy its mother gives it. The mother pays the cost of
    /// birth, made dearer by her age and by how complex the child is, and then fills the child up, or
    /// gives it all she has left if that isn't enough, which kills her. If the child is very different from her, not all of that
    /// gets to it, or if it's different enough, none does, and it doesn't live.
    /// </summary>
    /// <returns>The child, and how much of the energy she gave it was lost.</returns>
    public (Sabpole Child, float Lost) GiveBirth()
    {
        var pregnancy = Pregnancy ?? throw new InvalidOperationException("Not pregnant.");
        Pregnancy = null;
        FatheringCooldown = float.Max(FatheringCooldown, World.FixedForNow.CooldownAfterBirth);
        MotheringCooldown = World.FixedForNow.CooldownAfterBirth;

        Pay(EnergyUse.Birth, pregnancy.DeliveryCost);

        // What she hands over is the child's whatever her age; only the cost of birth grows with it. Never
        // more than she has, or dying in childbirth would make energy out of nothing.
        var given = float.Clamp(Energy, 0, pregnancy.ChildCapacity);
        Energy -= given;

        Mothered++;
        DiedGivingBirth = IsDead;
        this.birthFeeling = 1;

        var received = given * pregnancy.Viability;
        return (new(World, pregnancy.Child, pregnancy.FetusRadius, received), given - received);
    }

    // Saving.

    /// <summary>
    /// Everything about it now but its genome. Not what's only for drawing: where its fins are in
    /// their beat, and signs of trying to mate.
    /// </summary>
    internal StateFile ToFile()
    {
        OrderedDictionary<string, float> spent = [];
        foreach (var use in Enum.GetValues<EnergyUse>()) spent[Files.Name($"{use}")] = Spent(use);

        return new(
            Files.Format,
            Files.FromVector(Position),
            Rotation,
            Files.FromVector(Velocity),
            AngularVelocity,
            Age,
            this.spentPerArea,
            Radius,
            Energy,
            FoodOverlap,
            new(FatheringCooldown, MotheringCooldown),
            this.matingFeeling,
            Brain.ToFile(this.thinkingDue),
            new(StartingEnergy, Eaten, spent, Mothered, Fathered),
            Pregnancy?.ToFile(),
            new(this.bump, this.advance, this.eating, this.reachingFood, this.birthFeeling));
    }

    internal static Sabpole FromFile(World world, string id, Anatomy anatomy, StateFile file, IReadOnlyDictionary<MutationId, IMutation> mutations)
    {
        Files.CheckFormat(file.Format);

        var senses = file.Senses ?? new();

        Sabpole sabpole = new(world, anatomy, file.Radius, file.Energy)
        {
            Id = id,
            Position = Files.ToVector(file.Position),
            Rotation = file.Rotation,
            Velocity = Files.ToVector(file.Velocity),
            AngularVelocity = file.AngularVelocity,
            Age = file.Age,
            FoodOverlap = file.FoodOverlap,
            FatheringCooldown = file.Cooldowns.Fathering,
            MotheringCooldown = file.Cooldowns.Mothering,
            Pregnancy = file.Pregnancy is { } pregnancy ? Pregnancy.FromFile(world, pregnancy, mutations) : null,
            StartingEnergy = file.History.StartingEnergy,
            Eaten = file.History.Eaten,
            Mothered = file.History.Mothered,
            Fathered = file.History.Fathered,
            thinkingDue = file.Brain.ThinkingDue,
            matingFeeling = file.MatingFeeling,
            spentPerArea = file.SpentPerArea,
            bump = senses.Bump,
            advance = senses.Advance,
            eating = senses.Eating,
            reachingFood = senses.ReachingFood,
            birthFeeling = senses.Birth,
        };

        foreach (var use in Enum.GetValues<EnergyUse>()) sabpole.spent[(int)use] = file.History.Spent.GetValueOrDefault(Files.Name($"{use}"));

        sabpole.Brain.Restore(file.Brain);

        return sabpole;
    }
}
