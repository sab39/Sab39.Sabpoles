using System.Numerics;

using Sab39.Core.Components;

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

    // A stand-in for the brain's outputs, until there is a brain: every willingness at an average
    // level.
    private const float StandInWillingness = 0.5f;

    public float WillingnessToFather => StandInWillingness;
    public float WillingnessToMother => StandInWillingness;
    public float WillingnessToGiveBirth => StandInWillingness;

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
        // Nothing slows it and nothing puts it to sleep: it swims at whatever speed it is given.
        Body.LinearDamping = 0;
        Body.AngularDamping = 0;
        Body.SleepingAllowed = false;

        // Which way it faces is set from which way it is going, so collisions mustn't spin it.
        Body.FixedRotation = true;

        // Fully elastic and frictionless, so two sabpoles bounce apart. Aether's default restitution
        // of zero cancels their approach and leaves only the sideways part of their motion, which
        // swimming then scales back up - sending them off together in parallel.
        var fixture = Body.CreateFixture(new CircleShape(Radius, 1));
        fixture.Restitution = 1;
        fixture.Friction = 0;
    }

    /// <summary>
    /// Lives for <paramref name="seconds"/>: pays for staying alive, grows, and carries any child.
    /// </summary>
    /// <remarks>
    /// Growth only happens while there is energy to pay for it, so a starving sabpole stops growing
    /// before it dies.
    /// </remarks>
    public void Live(float seconds)
    {
        Energy -= WorldRules.MetabolismPerArea * Area * seconds;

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
