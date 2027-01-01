using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Evolution.Sleep;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// One living creature: what it was born as, and the state it is in.
/// </summary>
/// <remarks>
/// Round as far as bumping into things is concerned; the tadpole shape is only in how it is drawn.
///
/// What it can sense and do is up to its organs. This has what they all need, and gets them to do it in the right order: see <see cref="ISense"/>,
/// <see cref="IMovingOrgan"/>, <see cref="IActiveOrgan"/>, <see cref="ITouchingOrgan"/> and, for what they cost, <see cref="IOrganType"/>.
/// </remarks>
public sealed class Sabpole : IMover
{
    /// <param name="world">The world it's in.</param>
    /// <param name="phenotype">What it's born as. That can't be anybody else as well.</param>
    /// <param name="radius">How big it is to begin with.</param>
    /// <param name="energy">How much energy it has to begin with.</param>
    public Sabpole(World world, Phenotype phenotype, float radius, float energy)
    {
        World = world;
        Phenotype = phenotype;
        Body = phenotype.Body;
        Radius = radius;
        Energy = energy;
        StartingEnergy = energy;

        Body.ComeAlive(this);
        Brain = new(world, Body);
        this.thrustIndex = Brain.GetIndex(ThrustEffector.UniqueId);
        this.turnIndex = Brain.GetIndex(TurnEffector.UniqueId);
        this.fatherIndex = Brain.GetIndex(FatherEffector.UniqueId);
        this.motherIndex = Brain.GetIndex(MotherEffector.UniqueId);

        List<IOrgan> organs = [.. Body.GetOrgans<IOrgan>().Prepend(Body).Where(organ => !organ.IsUseless)];
        this.sensing =
        [
            .. from organ in organs
               group organ by organ.Type into same
               where same.Key is ISensingOrganType
               select ((ISensingOrganType)same.Key, (IReadOnlyList<IOrgan>)[.. same]),
        ];
        this.moving = [.. organs.OfType<IMovingOrgan>()];
        this.active = [.. organs.OfType<IActiveOrgan>()];
        this.touching = [.. organs.OfType<ITouchingOrgan>()];

        this.costs = new(world, Body, this);
        Density = this.costs.Density;
    }

    /// <summary>
    /// The world it's in.
    /// </summary>
    public World World { get; }

    public Phenotype Phenotype { get; }

    /// <remarks>
    /// The same as its <see cref="Phenotype"/>'s, which never changes. Kept here because getting it from there takes a while, and it's wanted all the time.
    /// </remarks>
    public SabpoleBody Body { get; }

    /// <summary>
    /// The brain it was born with, as it is now.
    /// </summary>
    public Brain Brain { get; }

    // Where the effectors that are wanted most often are in it.
    private readonly int thrustIndex;
    private readonly int turnIndex;
    private readonly int fatherIndex;
    private readonly int motherIndex;

    /// <summary>
    /// What its <see cref="ThrustEffector"/> says, or 0 without one or while it's asleep.
    /// </summary>
    internal float ThrustOutput => IsAsleep ? 0 : Brain.GetOutput(this.thrustIndex);

    /// <inheritdoc cref="ThrustOutput"/>
    internal float TurnOutput => IsAsleep ? 0 : Brain.GetOutput(this.turnIndex);

    /// <summary>
    /// What its <see cref="FatherEffector"/> says, or as unwilling as it can be while it's asleep.
    /// </summary>
    internal float FatherOutput => IsAsleep ? -1 : Brain.GetOutput(this.fatherIndex);

    /// <inheritdoc cref="FatherOutput"/>
    internal float MotherOutput => IsAsleep ? -1 : Brain.GetOutput(this.motherIndex);

    // Here as well as in its body, for smelling others, which doesn't need anything else from that.
    internal float WillingnessToFather => SabpoleBody.GetWillingness(FatherOutput);
    internal float WillingnessToMother => SabpoleBody.GetWillingness(MotherOutput);

    // Its organs, by what they do.
    private readonly (ISensingOrganType Type, IReadOnlyList<IOrgan> Organs)[] sensing;
    private readonly IMovingOrgan[] moving;
    private readonly IActiveOrgan[] active;
    private readonly ITouchingOrgan[] touching;

    private readonly BodyCosts costs;

    /// <summary>
    /// Its place in the order sabpoles came into the world, which tells any two apart the same way
    /// every run.
    /// </summary>
    public long Serial { get; internal set; }

    /// <summary>
    /// What it's called in a saved world, and stays called in any world it's put into. Empty until it comes into a world.
    /// </summary>
    public string Id { get; internal set; } = "";

    // How different it is from others.

    /// <summary>
    /// What tells it apart from every other sabpole there's been in any world, including those that aren't in one. Only for looking it up by, since it isn't the same every run.
    /// </summary>
    private readonly long identity = Interlocked.Increment(ref lastIdentity);

    private static long lastIdentity;

    /// <summary>
    /// How genetically different it is from each other sabpole that's come up so far, by <see cref="identity"/>.
    /// </summary>
    private readonly Dictionary<long, float> distances = [];

    /// <summary>
    /// Which settings <see cref="distances"/> and <see cref="infertilities"/> were worked out with: see <see cref="DistanceSettings"/>.
    /// </summary>
    private int distancesFor;

    /// <summary>
    /// How genetically different it is from another: see <see cref="GeneticDistance"/>. That's the same all their lives and takes a while to work out, so it's only done once for
    /// each pair, unless the settings it goes by change.
    /// </summary>
    public float GetGeneticDistance(Sabpole other)
    {
        var version = DistanceSettings.GetVersion(World);
        RefreshDistances(version);
        if (this.distances.TryGetValue(other.identity, out var distance)) return distance;

        // The same way round whichever asks, since adding up in another order can change the last bit, and a loaded world has to carry on exactly as it would have.
        var (first, second) = other.Serial < Serial ? (other, this) : (this, other);
        distance = GeneticDistance.Between(first.Phenotype, second.Phenotype, World);

        other.RefreshDistances(version);
        this.distances[other.identity] = distance;
        other.distances[this.identity] = distance;

        return distance;
    }

    /// <summary>
    /// How likely it is to be infertile with each that's come up so far, as the mother and as the father, by <see cref="identity"/>. That depends on <see cref="distances"/>, and is forgotten along with those.
    /// </summary>
    private readonly Dictionary<long, (float WithFather, float WithMother)> infertilities = [];

    /// <summary>
    /// The chance that it's infertile with another if that's the father, and if that's the mother: see <see cref="Mating.GetInfertility"/>. Only worked out once for each pair, like how different they are.
    /// </summary>
    /// <param name="other">The other.</param>
    /// <param name="version">What <see cref="DistanceSettings.GetVersion"/> says now, so that asking about several doesn't take working that out for each.</param>
    internal (float WithFather, float WithMother) GetInfertilityWith(Sabpole other, int version)
    {
        RefreshDistances(version);
        if (this.infertilities.TryGetValue(other.identity, out var infertility)) return infertility;

        var distance = GetGeneticDistance(other);
        infertility = (Mating.GetInfertility(World, Body, distance), Mating.GetInfertility(World, other.Body, distance));

        other.RefreshDistances(version);
        this.infertilities[other.identity] = infertility;
        other.infertilities[this.identity] = (infertility.WithMother, infertility.WithFather);

        return infertility;
    }

    /// <summary>
    /// Who it can smell that might mate with it, as of this step of its brain.
    /// </summary>
    internal NearbyMates NearbyMates { get; } = new();
    private void RefreshDistances(int version)
    {
        if (version == this.distancesFor) return;

        this.distances.Clear();
        this.infertilities.Clear();
        this.distancesFor = version;
    }

    // Where it is, and how it looks.

    public Vector2 Position { get; set; }

    GridSquare? IMover.Square { get; set; }

    /// <summary>
    /// Which way it's facing, in radians.
    /// </summary>
    public float Rotation { get; set; }

    public Vector2 Velocity { get; set; }

    /// <inheritdoc cref="Rotation"/>
    public float AngularVelocity { get; set; }

    public float Hue => Phenotype.Hue;

    /// <summary>
    /// How saturated its colour is, from 0 to 1: its energy as a fraction of capacity, so it greys
    /// as it starves - and fades from other eyes too.
    /// </summary>
    public float Saturation => EnergyFraction;

    public float Radius { get; private set; }

    public float Area => Circle.Area(Radius);

    /// <summary>
    /// How much of its full-grown area it has.
    /// </summary>
    public float GrownFraction => Area / Circle.Area(Body.AdultRadius.Value);

    /// <summary>
    /// How many times as heavy as usual it is for its size, which is how many times harder it is to get moving, stop and turn. As of when it last lived: see <see cref="Live"/>.
    /// </summary>
    public float Density { get; private set; }

    /// <summary>
    /// How heavy it is, for bouncing off others and drifting: its area, and more the more there is to it for that.
    /// </summary>
    public float Mass => Area * Density;

    // Energy.

    public float Energy { get; private set; }

    /// <summary>
    /// How much energy it can hold, which grows as it does, and as any child it's carrying does.
    /// </summary>
    public float Capacity => UsualCapacity + (Body.Pregnancy?.ExtraCapacity ?? 0);

    /// <summary>
    /// How much energy it can hold when it isn't pregnant.
    /// </summary>
    public float UsualCapacity => Body.GetStorage(World) * Area;

    /// <summary>
    /// Energy as a fraction of capacity, from 0 to 1.
    /// </summary>
    public float EnergyFraction => float.Clamp(Energy / Capacity, 0, 1);

    /// <summary>
    /// How much energy it has to draw on: what it has now, and what it would get from everything in its stomach.
    /// </summary>
    public float Reserves => Energy + stomachEnergy;

    private float stomachEnergy => Body.Stomach?.GetEnergy(this) ?? 0;

    /// <summary>
    /// <see cref="Reserves"/> as a fraction of capacity, but never more than 1. That's what breeding goes by, and how much energy it feels it has, since one with a full stomach has plenty however little of it has turned into energy yet.
    /// </summary>
    public float ReserveFraction => float.Clamp(Reserves / Capacity, 0, 1);

    /// <summary>
    /// Whether it's run out of energy or health.
    /// </summary>
    /// <remarks>
    /// Aging never takes away all of its health, so that doesn't have to be worked out, since this is asked every tick.
    /// </remarks>
    public bool IsDead => Energy <= 0 || HealthBesidesAge <= 0;

    // Aging and health.

    /// <summary>
    /// How long it has been alive, in seconds, from birth.
    /// </summary>
    public float Age { get; private set; }

    /// <summary>
    /// What aging has done to it so far, as how many times less <see cref="MaxHealth"/> is than it was at birth.
    /// </summary>
    /// <remarks>
    /// 1 at birth, growing exponentially with <see cref="Wear"/>. Kept for as long as that's the same, since it's wanted several times a tick.
    /// </remarks>
    public float Aging
    {
        get
        {
            var wear = Wear;
            if (wear != this.agedFor) (this.agedFor, field) = (wear, float.Exp(wear));

            return field;
        }
    }

    private float agedFor = float.NaN;

    /// <summary>
    /// How worn out it is, by everything it has spent energy on and by time: 0 at birth, 1 more for every
    /// <see cref="BodySettings.AgingExertion"/> of <see cref="Exertion"/>, and
    /// <see cref="BodySettings.AgingPerHour"/> more every hour. So one that hardly exerts itself ages more
    /// slowly, but it still ages if the world has any of the second.
    /// </summary>
    public float Wear
    {
        get
        {
            var rules = World.Get<BodySettings>();
            return (Exertion / rules.AgingExertion) + (rules.AgingPerHour * Age / 3600);
        }
    }

    /// <summary>
    /// How much energy it has spent in its life, as a multiple of <see cref="exertionCapacity"/> at the time. Before aging
    /// made it dearer, so that aging doesn't make it age faster.
    /// </summary>
    internal float Exertion { get; private set; }

    /// <summary>
    /// How much energy counts as all it can hold, for how much spending some wears it out: what it can when it isn't pregnant, and what it would get from what's in its stomach.
    /// </summary>
    /// <remarks>
    /// So that those with plenty to live on, such as carnivores that have just eaten, don't grow old so fast for spending more. They do when they're hungry.
    /// </remarks>
    private float exertionCapacity
        => UsualCapacity + stomachEnergy;

    /// <summary>
    /// The healthiest it can be: 1 at birth, falling towards 0 as it ages.
    /// </summary>
    public float MaxHealth => 1 / Aging;

    /// <summary>
    /// How healthy it is, from 1 down to 0, when it dies. Never more than <see cref="MaxHealth"/>, which is what it is unless it's been hurt.
    /// </summary>
    public float Health => float.Min(HealthBesidesAge, MaxHealth);

    /// <summary>
    /// How healthy it would be if it hadn't aged since it last healed or was hurt.
    /// </summary>
    internal float HealthBesidesAge { get; private set; } = 1;

    /// <summary>
    /// How badly hurt it is, from 0 for as healthy as it can be at its age to 1.
    /// </summary>
    public float Injury => HealthBesidesAge >= MaxHealth ? 0 : 1 - (HealthBesidesAge / MaxHealth);

    /// <summary>
    /// How many times what something costs it really pays: more the less healthy it is. How plentiful energy is makes no difference, since that's only what eating gives.
    /// </summary>
    public float CostFactor => 1 / Health;

    /// <summary>
    /// How effective what it does is: 1 at perfect health, falling towards 0.
    /// </summary>
    public float Effectiveness => Health;

    /// <summary>
    /// Takes away some of its health, which it feels.
    /// </summary>
    /// <returns>How much it lost, which is never more than it had.</returns>
    public float Hurt(float damage)
    {
        var before = Health;
        if (before <= 0 || damage <= 0) return 0;

        HealthBesidesAge = float.Max(0, before - damage);
        var lost = before - HealthBesidesAge;
        Body.NoteHurt(lost / MaxHealth);

        return lost;
    }

    /// <summary>
    /// Gets back some of the health it's lost, if it has enough energy to spare or is asleep. It's slower the more energy it's spending on everything else, so it's quickest asleep.
    /// </summary>
    /// <remarks>
    /// What that costs isn't any dearer for being unhealthy, or it could hardly ever recover from being badly hurt. Nor does it age it, so it can recover completely.
    /// </remarks>
    /// <param name="seconds">How long for.</param>
    /// <param name="spent">How much energy it's spent on everything else in that time.</param>
    private void Heal(float seconds, float spent)
    {
        var rules = World.Get<HealthSettings>();
        var most = seconds / rules.HealingTime;
        var healed = 0f;
        if (Injury > 0 && (IsAsleep || EnergyFraction > rules.HealingEnergy))
        {
            healed = float.Min(MaxHealth - Health, most / (1 + (spent / (Area * seconds * rules.HealingHalvingExertion))));

            // Whatever it gets from its stomach while it's asleep has to leave it with more than it had.
            if (IsAsleep) healed = float.Min(healed, World.Get<SleepSettings>().SleepingHealingShare * (Body.Stomach?.Digested ?? 0) / (rules.HealingCostPerArea * Area));
        }

        Body.NoteHealing(healed / most);
        if (healed <= 0) return;

        HealthBesidesAge = Health + healed;

        Spend(EnergyUse.Healing, rules.HealingCostPerArea * Area * healed);
    }

    /// <summary>
    /// Pays a cost, made dearer by being unhealthy, and notes what it was for. Only the
    /// cost itself counts towards aging.
    /// </summary>
    public void Pay(EnergyUse use, float cost)
    {
        Spend(use, cost * CostFactor);
        Exertion += cost / exertionCapacity;
    }

    /// <summary>
    /// The same, for what having a child costs, which comes straight out of its stomach as long as there's anything in that. So that's on top of what it digests anyway, and doesn't leave it with any less energy.
    /// </summary>
    internal void PayForChild(EnergyUse use, float cost)
    {
        Pay(use, cost);
        Body.Stomach?.Digest(this, cost * CostFactor);
    }

    /// <summary>
    /// How much it's spent so far this time it's lived, which is only for working out how fast it heals.
    /// </summary>
    private float spentLiving;

    private void Spend(EnergyUse use, float paid)
    {
        Energy -= paid;
        this.spentLiving += paid;
        this.spent[EnergyUses.IndexOf(use)] += paid;
        KeepAlive();
    }

    /// <summary>
    /// If it's run out of energy but there's still something in its stomach, gets just enough out of that to go on living.
    /// </summary>
    /// <remarks>
    /// It usually falls asleep long before that: see <see cref="IsAsleep"/>. This is for what costs a lot at once, such as giving birth.
    /// </remarks>
    private void KeepAlive()
    {
        if (Energy <= 0 && Body.Stomach is { Contents: > 0 } stomach) stomach.Digest(this, (LeastToLiveOn * UsualCapacity) - Energy);
    }

    /// <summary>
    /// How full of energy that leaves it, as a fraction.
    /// </summary>
    private const float LeastToLiveOn = 0.01f;

    /// <summary>
    /// Gets energy from something it's eaten, as far as it has room for it.
    /// </summary>
    public void Gain(float energy)
    {
        var gained = float.Min(Capacity - Energy, energy);
        Energy += gained;
        Eaten += gained;
    }

    /// <summary>
    /// The same, for what it's got by digesting meat.
    /// </summary>
    internal void GainFromMeat(float energy)
    {
        var before = Eaten;
        Gain(energy);
        EatenAsMeat += Eaten - before;
    }

    /// <summary>
    /// What's left of it now that it's dead, as big as it was: richer for how much energy it still had, and for how much it could hold when it wasn't pregnant, and much poorer the bigger a stomach it had. What's in that doesn't count.
    /// </summary>
    public Corpse LeaveCorpse()
    {
        var rules = World.Get<MeatSettings>();

        // What one its size could usually hold.
        var usual = World.Get<BodySettings>().EnergyPerArea * Area;
        var richness = ((rules.CorpseRichness * UsualCapacity) + (rules.CorpseEnergyRichness * float.Max(0, Energy))) / usual;
        if (Body.Stomach is { } stomach) richness *= float.Exp2(-stomach.Size.Value / rules.HalfCorpseStomach);

        return new(World, Position, Radius, richness);
    }

    /// <summary>
    /// Hands over energy, whatever its age, straight out of its stomach as far as there's enough in that. Never more than it has altogether, or dying of that would make energy out of nothing.
    /// </summary>
    /// <returns>How much it gave.</returns>
    internal float GiveUp(float energy)
    {
        var given = float.Clamp(Reserves, 0, energy);
        Energy -= given;
        Body.Stomach?.Digest(this, given);
        KeepAlive();

        return given;
    }

    // Sleeping.

    /// <summary>
    /// Whether it's asleep, which only those with something in their stomachs ever are: see <see cref="SleepSettings"/>.
    /// </summary>
    /// <remarks>
    /// Nothing that costs energy happens then except for healing. It doesn't think, sense or learn, swim, turn, eat, mate or grow, nor does any child it's carrying, and its claws don't hurt anybody. All it does is digest.
    /// The water still carries it about.
    /// </remarks>
    public bool IsAsleep { get; private set; }

    /// <summary>
    /// Falls asleep if it's low on energy with food in its stomach, and wakes up when it has enough again or has no more food. But never in the middle of a meal, or one that woke up because its stomach was empty would only ever get one bite.
    /// </summary>
    private void SleepOrWake()
    {
        var rules = World.Get<SleepSettings>();
        IsAsleep = Body.Stomach is { Contents: > 0 } && !Body.IsFillingStomach && EnergyFraction < (IsAsleep ? rules.WakingEnergy : rules.SleepingEnergy);
    }

    // Thinking.

    /// <summary>
    /// Time owed to thinking that hasn't added up to a whole brain step yet, in seconds.
    /// </summary>
    internal float ThinkingDue { get; private set; }

    /// <summary>
    /// How long there is between brain steps, in seconds.
    /// </summary>
    private float stepLength => 1 / World.Get<BrainSettings>().BrainStepsPerSecond;

    /// <summary>
    /// Steps the brain as many times as <paramref name="seconds"/> has room for, at the fixed
    /// thinking rate, sensing before each step and learning after it. Not while it's asleep.
    /// </summary>
    public void Think(float seconds)
    {
        ThinkingDue += seconds;
        while (ThinkingDue >= stepLength)
        {
            // The time still goes by, since that's what says when it's time to live.
            if (IsAsleep)
            {
                ThinkingDue -= stepLength;
                continue;
            }

            NearbyMates.Forget();
            foreach (var (type, organs) in this.sensing) type.Sense(this, organs);

            Brain.Sense(this);
            Brain.Step();

            // Only age makes it worse at learning. Being hurt is when it has the most to learn.
            Brain.Learn(Body.Satisfaction, Body.Agony, MaxHealth);
            ThinkingDue -= stepLength;
        }
    }

    // Moving.

    private readonly Motion motion = new();

    /// <summary>
    /// How fast the water would carry it along where it was when it last lived, or null if that hasn't been worked out since.
    /// </summary>
    /// <remarks>
    /// That's often enough, since it doesn't get far in between, and working it out takes longer than all the rest of moving.
    /// </remarks>
    internal Vector2? Drift { get; private set; }

    /// <summary>
    /// Moves through the water: its organs push it along, slow it and turn it, and the water drags
    /// against all of that, taking it along with the current unless it's holding still.
    /// </summary>
    /// <remarks>
    /// Drag as Box2D and Aether apply it, dividing by one plus drag times the step, so movement
    /// feels as it did when Aether ran it.
    /// </remarks>
    public void Move(float seconds)
    {
        var rules = World.Rules;
        var motion = this.motion;
        motion.Start(seconds, Rotation, Drift ??= World.Currents.Drift(Position, Mass));

        foreach (var organ in this.moving) organ.Push(this, motion);
        motion.Velocity = (Velocity + ((motion.Acceleration + (motion.Drift * rules.WaterDrag)) * seconds)) / (1 + (seconds * rules.WaterDrag));

        foreach (var organ in this.moving) organ.Brake(this, motion);
        Velocity = motion.Velocity;

        foreach (var organ in this.moving) organ.Steer(this, motion);
        AngularVelocity = (AngularVelocity + (motion.AngularAcceleration * seconds)) / (1 + (seconds * rules.TurnDrag));

        Position = Torus.Wrap(Position + (Velocity * seconds));
        Rotation = WithinHalfTurn(Rotation + (AngularVelocity * seconds));
    }

    /// <summary>
    /// The same angle as from half a turn one way to half a turn the other.
    /// </summary>
    /// <remarks>
    /// Mostly it is already, and finding the remainder is slow even when there's nothing to take off.
    /// </remarks>
    private static float WithinHalfTurn(float angle) => float.Abs(angle) <= float.Pi ? angle : float.Ieee754Remainder(angle, float.Tau);

    public static Vector2 GetHeading(float angle)
    {
        var (sin, cos) = float.SinCos(angle);
        return new(cos, sin);
    }

    /// <summary>
    /// Which way something is compared with the way it's facing: 0 straight ahead, up to 1 clockwise and down to -1 anticlockwise for right behind.
    /// </summary>
    /// <param name="way">The way to it in the world, however long that is. If that's zero, so is this.</param>
    public float GetBearing(Vector2 way)
        => way == Vector2.Zero ? 0 : float.Ieee754Remainder(float.Atan2(way.Y, way.X) - Rotation, float.Tau) / float.Pi;

    /// <summary>
    /// It's just started touching another sabpole.
    /// </summary>
    public void Touch(Sabpole other)
    {
        foreach (var organ in this.touching) organ.Touch(this, other);
    }

    // Living.

    /// <summary>
    /// Time it hasn't lived yet, in seconds: see <see cref="Live"/>.
    /// </summary>
    internal float LivingDue { get; private set; }

    /// <summary>
    /// The longest it goes without living, in seconds, for a brain that steps less often than that.
    /// </summary>
    private const float LongestBetweenLiving = 0.1f;

    /// <summary>
    /// Lives for <paramref name="seconds"/>, or lets that add up until it's time to: ages, pays for staying alive and for whatever it's done,
    /// grows, and does whatever else its organs do, eating included.
    /// </summary>
    /// <remarks>
    /// That's just before each step of its brain, since doing it every tick takes a lot of working out. So it's been willing to do, and trying to do, the same
    /// things for all the time it's paying for, and what it senses is up to date. What it does that varies from tick to tick is added up as it happens: see
    /// <see cref="IOrganType.TakeExertion"/>. So nothing's free for being timed well.
    ///
    /// Growth slows in proportion to how full of energy it is, so a hungry sabpole grows slowly until it eats
    /// rather than spending the last of its energy on getting bigger.
    ///
    /// Only being alive costs almost nothing. The rest is for having and using its organs, which is up to each type of those. Using any of them costs a little more
    /// the more willing it is to mate, so being willing costs nothing while it isn't doing anything.
    ///
    /// Every cost but healing's is multiplied by <see cref="CostFactor"/>, and adds to <see cref="Aging"/>.
    /// </remarks>
    /// <returns>Whether it was time to.</returns>
    public bool Live(float seconds)
    {
        LivingDue += seconds;

        // If it won't think in the next tick, there's no hurry.
        if (ThinkingDue + seconds < stepLength && LivingDue < LongestBetweenLiving) return false;

        LiveFor(LivingDue);
        LivingDue = 0;

        return true;
    }

    private void LiveFor(float seconds)
    {
        Age += seconds;
        Density = this.costs.Density;

        this.spentLiving = 0;

        var exertion = this.costs.Charge(this, seconds);
        if (exertion != 0) Pay(EnergyUse.Mating, Body.WillingnessCost * exertion);

        if (!IsAsleep) Grow(seconds);

        foreach (var organ in this.active) organ.Act(this, seconds);

        Heal(seconds, this.spentLiving);
        SleepOrWake();

        Drift = null;
    }

    private void Grow(float seconds)
    {
        var grown = Growth.Grow(Radius, Body, seconds * EnergyFraction);
        var growthCost = Growth.Cost(World, Radius, grown);
        if (growthCost * CostFactor >= Energy) return;

        Pay(EnergyUse.Growth, growthCost);
        Radius = grown;
    }

    // Its life so far. Nothing in the simulation reads any of it: it's for watching.

    /// <summary>
    /// What each of <see cref="OrganMeasure.All"/> comes to for it, in the same order. Its organs are the same all its life, so that's only worked out once.
    /// </summary>
    public IReadOnlyList<float?> Measures => field ??= [.. OrganMeasure.All.Select(measure => measure.GetValue(Body))];

    private readonly float[] spent = new float[EnergyUses.All.Length];

    /// <summary>
    /// How much energy it has spent on something in its life so far.
    /// </summary>
    public float GetSpent(EnergyUse use) => this.spent[EnergyUses.IndexOf(use)];

    /// <summary>
    /// How much energy it has got from eating in its life so far.
    /// </summary>
    public float Eaten { get; private set; }

    /// <summary>
    /// How much of that was from meat.
    /// </summary>
    public float EatenAsMeat { get; private set; }

    /// <summary>
    /// How many children it's given birth to.
    /// </summary>
    public int Mothered { get; internal set; }

    /// <summary>
    /// How many children have been conceived with it as the father, whether or not they've been born.
    /// </summary>
    public int Fathered { get; internal set; }

    /// <summary>
    /// Whether giving birth killed it.
    /// </summary>
    public bool DiedGivingBirth { get; internal set; }

    /// <summary>
    /// How much energy it started its life with.
    /// </summary>
    public float StartingEnergy { get; private set; }

    /// <summary>
    /// Puts back what it was like when it was saved, apart from what's in its organs and brain and how it was moving. Its size and energy are what it was made with.
    /// </summary>
    internal void Restore(float health, float age, float exertion, float thinkingDue, float livingDue, float startingEnergy, float eaten, float eatenAsMeat, Vector2? drift, bool isAsleep, Func<EnergyUse, float> spent, float? density = null)
    {
        Density = density ?? this.costs.Density;
        HealthBesidesAge = health;
        (Age, Exertion, ThinkingDue, LivingDue, StartingEnergy, Eaten, EatenAsMeat, Drift, IsAsleep) = (age, exertion, thinkingDue, livingDue, startingEnergy, eaten, eatenAsMeat, drift, isAsleep);
        foreach (var (i, use) in EnergyUses.All.Index()) this.spent[i] = spent(use);
    }
}
