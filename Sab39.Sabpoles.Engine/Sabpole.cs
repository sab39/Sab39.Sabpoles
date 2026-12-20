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

            Brain.Step();
            Brain.Learn(Satisfaction);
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
    /// Lives for <paramref name="seconds"/>: pays for staying alive, swimming and learning, grows,
    /// and carries any child.
    /// </summary>
    /// <remarks>
    /// Growth only happens while there is energy to pay for it, so a starving sabpole stops growing
    /// before it dies.
    ///
    /// Learning is charged on raw satisfaction, so being blissed out costs energy even though
    /// diminishing returns mean it teaches almost nothing.
    /// </remarks>
    public void Live(float seconds)
    {
        var costPerArea = WorldRules.MetabolismPerArea
            + (WorldRules.SwimCostPerArea * Thrust)
            + (FixedForNow.LearningCostPerArea * float.Abs(Satisfaction));
        Energy -= costPerArea * Area * seconds;

        var grown = Growth.Grow(Radius, Genome, seconds);
        var growthCost = Growth.Cost(Radius, grown);
        if (growthCost < Energy)
        {
            Energy -= growthCost;
            Radius = grown;
        }

        if (Pregnancy is { } pregnancy) Energy -= pregnancy.Advance(seconds);

        MatingCooldown = float.Max(0, MatingCooldown - seconds);
        Mothering?.Advance(seconds);
        FatheredBy?.Advance(seconds);
        UnpairedFathering?.Advance(seconds);
    }

    public void Eat(Plant plant) => Energy = float.Min(Capacity, Energy + plant.Energy);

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
        Energy -= WorldRules.MatingCostFraction * Capacity;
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
    /// energy and the cost of birth, which may be more than she has.
    /// </summary>
    public Sabpole GiveBirth()
    {
        var pregnancy = Pregnancy ?? throw new InvalidOperationException("Not pregnant.");
        Pregnancy = null;

        var childArea = Growth.Area(pregnancy.FetusRadius);
        var childEnergy = WorldRules.NewbornEnergyFraction * WorldRules.EnergyPerArea * childArea;

        Energy -= childEnergy + (WorldRules.BirthCostPerArea * childArea);

        return new(pregnancy.ChildGenome, pregnancy.FetusRadius, childEnergy);
    }
}
