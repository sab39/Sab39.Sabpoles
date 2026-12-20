using System.Numerics;

using Sab39.Core.Components;
using Sab39.Sabpoles.Engine.Brains;

using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One creature: what it inherited, and the state it is in.
/// </summary>
/// <remarks>
/// Round as far as the physics is concerned; the tadpole shape is only in how it is drawn.
///
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class Sabpole(Genome genome, float radius, float energy) : SabpolesObjectBase
{
    public Genome Genome { get; } = genome;

    /// <remarks>
    /// Pushed straight through to the fixture while attached, since growing is the one thing that
    /// changes a body's shape after it is built.
    /// </remarks>
    public float Radius
    {
        get;
        private set
        {
            this.SetProperty(ref field, value);
            if (!IsAttached) return;

            Body.FixtureList[0].Shape.Radius = value;
            Body.ResetMassData();
        }
    } = radius;

    public float Area => Growth.Area(Radius);

    public float Energy { get; private set => this.SetProperty(ref field, value); } = energy;

    /// <summary>
    /// How much energy it can hold, which grows as it does.
    /// </summary>
    public float Capacity => WorldRules.EnergyPerArea * Area;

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
    /// 1 at birth, growing exponentially over <see cref="FixedForNow.AgingTimescale"/>.
    /// </remarks>
    public float Aging => float.Exp(Age / FixedForNow.AgingTimescale);

    /// <summary>
    /// How effective what it does is, after aging: 1 at birth, falling towards 0.
    /// </summary>
    public float Effectiveness => 1 / Aging;

    /// <summary>
    /// How much plant it is overlapping, as a fraction of its own area, up to 1, as of the last
    /// time it was fed.
    /// </summary>
    public float FoodOverlap { get; private set; }

    public Pregnancy? Pregnancy { get; private set => this.SetProperty(ref field, value); }

    /// <summary>
    /// How long until it can try to mate again, in seconds.
    /// </summary>
    public float MatingCooldown { get; private set; }

    /// <summary>
    /// The brain it was born with, as it is now.
    /// </summary>
    public Brain Brain { get; } = new(genome.Brain);

    /// <summary>
    /// What the left eye saw the last time the brain looked: see <see cref="Vision"/>.
    /// </summary>
    public float LeftSight { get; private set; }

    /// <summary>
    /// What the right eye saw the last time the brain looked: see <see cref="Vision"/>.
    /// </summary>
    public float RightSight { get; private set; }

    /// <summary>
    /// Time owed to thinking that hasn't added up to a whole brain step yet, in seconds.
    /// </summary>
    private float thinkingDue;

    /// <summary>
    /// Steps the brain as many times as <paramref name="seconds"/> has room for, at the fixed
    /// thinking rate, looking before each step and learning after it.
    /// </summary>
    /// <param name="look">
    /// What the left and right eyes see now. Only called when a step is due.
    /// </param>
    public void Think(float seconds, Func<(float Left, float Right)> look)
    {
        const float stepLength = 1 / FixedForNow.BrainStepsPerSecond;

        this.thinkingDue += seconds;
        while (this.thinkingDue >= stepLength)
        {
            (LeftSight, RightSight) = look();
            Brain.SetInput(Inputs.LeftEye, LeftSight);
            Brain.SetInput(Inputs.RightEye, RightSight);
            Brain.SetInput(Inputs.Energy, (2 * EnergyFraction) - 1);
            Brain.SetInput(Inputs.Food, FoodOverlap);

            Brain.Step();
            Brain.Learn(Satisfaction, Effectiveness);
            this.thinkingDue -= stepLength;
        }
    }

    /// <summary>
    /// How hard it is swimming forward, from 0 to 1.
    /// </summary>
    public float Thrust => float.Max(0, Brain[Outputs.Thrust]);

    /// <summary>
    /// How hard it is turning, from -1 to 1: positive is clockwise on screen.
    /// </summary>
    public float Turn => Brain[Outputs.Turn];

    /// <summary>
    /// How hard its thrust is pushing it forward, in world units per second squared: thrust, times
    /// how strong its muscles are, weakened by age.
    /// </summary>
    public float SwimAcceleration => Thrust * Genome.MuscleStrength * WorldRules.MaxSwimAcceleration * Effectiveness;

    /// <summary>
    /// How hard it is deliberately turning, in radians per second squared: turn, times how long its
    /// tail is, weakened by age.
    /// </summary>
    public float TurnAcceleration => Turn * Genome.TailLength * WorldRules.MaxTurnAcceleration * Effectiveness;

    /// <summary>
    /// How strongly its tail turns it to face the way it is moving, per unit of sideways speed:
    /// longer tails more, as a side effect of being better for turning deliberately.
    /// </summary>
    /// <remarks>
    /// Not weakened by age: it's the water dragging on the tail, not anything the sabpole does.
    /// </remarks>
    public float TailStability => Genome.TailLength * WorldRules.TailStabilityPerLength;

    /// <summary>
    /// How satisfied it is, from -1 to 1, before diminishing returns: what learning runs on, and
    /// what learning's energy cost is charged on.
    /// </summary>
    public float Satisfaction => Brain[Outputs.Satisfaction];

    // Every willingness is an output from -1 to 1 read as 0 to 1, so an output at rest is an
    // average 0.5.
    private float Willingness(NodeId output) => (Brain[output] + 1) / 2;

    public float WillingnessToFather => Willingness(Outputs.WillingnessToFather);
    public float WillingnessToMother => Willingness(Outputs.WillingnessToMother);
    public float WillingnessToGiveBirth => Willingness(Outputs.WillingnessToGiveBirth);
    public float WillingnessToEat => Willingness(Outputs.WillingnessToEat);

    /// <summary>
    /// Whether it eats food it touches: when its energy is at or below a level its willingness
    /// sets.
    /// </summary>
    /// <remarks>
    /// From <see cref="WorldRules.LeastHunger"/> at no willingness up through all of capacity at
    /// full willingness, so average willingness eats below 60% and full willingness eats anything.
    /// </remarks>
    public bool WantsToEat
        => EnergyFraction <= float.Lerp(WorldRules.LeastHunger, 1, WillingnessToEat);

    /// <summary>
    /// Whether it gives birth now: once the pregnancy has cost as much as its willingness allows.
    /// </summary>
    /// <remarks>
    /// Average willingness gives birth at <see cref="WorldRules.AveragePregnancyCost"/>; full
    /// willingness at once, and none at twice the average.
    /// </remarks>
    public bool IsDueToGiveBirth
        => Pregnancy?.Cost >= WorldRules.AveragePregnancyCost * 2 * (1 - WillingnessToGiveBirth);

    public bool CanTryToMate => MatingCooldown <= 0 && Pregnancy is null;

    /// <summary>
    /// How many other living sabpoles it isn't genetically compatible with: not more likely than
    /// not to be fertile together. Refreshed now and then rather than kept exact.
    /// </summary>
    public int IncompatibleCount { get; internal set => this.SetProperty(ref field, value); }

    /// <summary>
    /// How close it is to trying to father on contact, from 0 to 1: willingness and energy against
    /// the threshold, or 0 while it can't try at all, during the cooldown or while pregnant. At 1
    /// it would try.
    /// </summary>
    public float ReadinessToFather => Readiness(WillingnessToFather);

    /// <summary>
    /// How close it is to trying to mother on contact, from 0 to 1, as for
    /// <see cref="ReadinessToFather"/>.
    /// </summary>
    public float ReadinessToMother => Readiness(WillingnessToMother);

    private float Readiness(float willingness)
        => CanTryToMate ? float.Clamp((willingness + EnergyFraction) / WorldRules.MatingThreshold, 0, 1) : 0;

    protected override void InitializeBody()
    {
        // The water drags against moving and turning alike, so a sabpole that stops swimming
        // drifts to a halt. Never asleep: its brain decides when it moves, not Aether.
        Body.LinearDamping = WorldRules.WaterDrag;
        Body.AngularDamping = WorldRules.TurnDrag;
        Body.SleepingAllowed = false;

        // Fully elastic and frictionless, so two sabpoles bounce apart, and a glancing blow doesn't
        // spin either of them.
        var fixture = Body.CreateFixture(new CircleShape(Radius, 1));
        fixture.Restitution = 1;
        fixture.Friction = 0;
    }

    /// <summary>
    /// Lives for <paramref name="seconds"/>: ages, pays for staying alive, swimming and learning,
    /// grows, and carries any child.
    /// </summary>
    /// <remarks>
    /// Growth only happens while there is energy to pay for it, so a starving sabpole stops growing
    /// before it dies.
    ///
    /// Staying alive costs more with a longer tail and with more efficient eating, both being more
    /// body to keep. Swimming is charged on thrust times muscle strength, so stronger muscles cost
    /// more to use, and turning on turn times tail length likewise. Learning is charged on raw
    /// satisfaction, so being blissed out costs energy even though diminishing returns mean it
    /// teaches almost nothing. Every cost is multiplied by <see cref="Aging"/>.
    /// </remarks>
    public void Live(float seconds)
    {
        Age += seconds;
        FinPhase = (FinPhase + (float.Tau * FinBeatsPerSecond * Thrust * seconds)) % float.Tau;

        var costPerArea = WorldRules.MetabolismPerArea
            + (WorldRules.TailUpkeepPerArea * Genome.TailLength)
            + (WorldRules.EatingUpkeepPerArea * Genome.EatingEfficiency)
            + (WorldRules.SwimCostPerArea * Thrust * Genome.MuscleStrength)
            + (WorldRules.TurnCostPerArea * float.Abs(Turn) * Genome.TailLength)
            + (FixedForNow.LearningCostPerArea * float.Abs(Satisfaction));
        Pay(costPerArea * Area * seconds);

        var grown = Growth.Grow(Radius, Genome, seconds);
        var growthCost = Growth.Cost(Radius, grown) * Aging;
        if (growthCost < Energy)
        {
            Energy -= growthCost;
            Radius = grown;
        }

        if (Pregnancy is { } pregnancy) Pay(pregnancy.Advance(seconds));

        MatingCooldown = float.Max(0, MatingCooldown - seconds);
        Mothering?.Advance(seconds);
        FatheredBy?.Advance(seconds);
        UnpairedFathering?.Advance(seconds);
    }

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
    /// Pays a cost, made dearer by aging.
    /// </summary>
    private void Pay(float cost) => Energy -= cost * Aging;

    /// <summary>
    /// Eats from the plants it is touching for <paramref name="seconds"/>, if it wants to, and notes
    /// how much plant it is overlapping either way.
    /// </summary>
    /// <remarks>
    /// Its eating efficiency, weakened by age, is how much plant area it can take per second, taken
    /// from the plants in turn. It never takes more than it has room for.
    ///
    /// Touching nothing, it pays a little for being ready to eat, in proportion to its willingness
    /// and its eating efficiency.
    /// </remarks>
    public void Feed(IReadOnlyList<Plant> touching, float seconds)
    {
        FoodOverlap = float.Min(1, touching.Sum(plant => Overlap(plant)) / Area);

        if (touching.Count == 0)
        {
            Pay(WorldRules.IdleAppetiteCostPerArea * Genome.EatingEfficiency * WillingnessToEat * Area * seconds);
            return;
        }

        if (!WantsToEat) return;

        var room = (Capacity - Energy) / WorldRules.PlantEnergyPerArea;
        var appetite = float.Min(room, Genome.EatingEfficiency * Effectiveness * seconds);

        foreach (var plant in touching)
        {
            if (appetite <= 0) break;

            var eaten = plant.Shrink(appetite);
            appetite -= eaten;
            Energy = float.Min(Capacity, Energy + (eaten * WorldRules.PlantEnergyPerArea));
        }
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

        // The two circular segments either side of the chord the circles cross at.
        var rAngle = float.Acos(((distance * distance) + (r * r) - (p * p)) / (2 * distance * r));
        var pAngle = float.Acos(((distance * distance) + (p * p) - (r * r)) / (2 * distance * p));

        return (r * r * (rAngle - (float.Sin(2 * rAngle) / 2))) + (p * p * (pAngle - (float.Sin(2 * pAngle) / 2)));
    }

    /// <summary>
    /// Whether it tries to mate in a role it is this willing to take, given its energy.
    /// </summary>
    /// <returns>
    /// How far over the threshold it is, or null if it doesn't try.
    /// </returns>
    public float? MatingExcess(float willingness)
    {
        if (!CanTryToMate) return null;

        var excess = willingness + EnergyFraction - WorldRules.MatingThreshold;
        return excess > 0 ? excess : null;
    }

    /// <summary>
    /// Pays for trying to mate, and starts the wait before it can try again.
    /// </summary>
    public void PayForMating()
    {
        Pay(WorldRules.MatingCostFraction * Capacity);
        MatingCooldown = FixedForNow.MatingCooldown;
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

    public void SignalMothering(Sabpole partner) => Mothering = new(LocalAngleTowards(partner), Genome.Hue);

    public void SignalFatheredBy(Sabpole father) => FatheredBy = new(LocalAngleTowards(father), father.Genome.Hue);

    public void SignalUnpairedFathering(Sabpole partner)
    {
        var offset = partner.Position - Position;
        var direction = offset.LengthSquared() > 0 ? Vector2.Normalize(offset) : Vector2.UnitX;

        UnpairedFathering = new(Position + (direction * Radius * 0.9f), direction, Radius);
    }

    /// <summary>
    /// The direction of <paramref name="other"/> relative to the way this one is facing.
    /// </summary>
    private float LocalAngleTowards(Sabpole other)
    {
        var offset = other.Position - Position;
        return float.Atan2(offset.Y, offset.X) - Rotation;
    }

    public void Conceive(Genome childGenome) => Pregnancy = new(childGenome);

    /// <summary>
    /// The child, as big as it grew, with the energy its mother gives it. The mother pays that
    /// energy and the cost of birth, made dearer by her age, which may be more than she has.
    /// </summary>
    public Sabpole GiveBirth()
    {
        var pregnancy = Pregnancy ?? throw new InvalidOperationException("Not pregnant.");
        Pregnancy = null;

        var childArea = Growth.Area(pregnancy.FetusRadius);
        var childEnergy = WorldRules.NewbornEnergyFraction * WorldRules.EnergyPerArea * childArea;

        // What she hands over is the child's whatever her age; only the cost of birth grows with it.
        Energy -= childEnergy;
        Pay(WorldRules.BirthCostPerArea * childArea);

        return new(pregnancy.ChildGenome, pregnancy.FetusRadius, childEnergy);
    }
}
