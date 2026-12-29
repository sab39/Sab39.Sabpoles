using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What the simulation needs to know about what a sabpole was born as, which is fixed for its whole life.
/// </summary>
/// <remarks>
/// Read out of its <see cref="Phenotype"/> once, since much of it is needed several times every tick, and organs have to be looked for.
/// </remarks>
public sealed class Anatomy
{
    public Anatomy(Phenotype phenotype)
    {
        Phenotype = phenotype;

        var body = phenotype.Body;
        AdultRadius = body.AdultRadius.Value;
        GrowthRate = body.GrowthRate.Value;
        BirthRadius = body.BirthSize.Value * AdultRadius;
        EatingEfficiency = body.EatingEfficiency.Value;
        EnergyStorage = body.EnergyStorage.Value;
        FertileDistance = body.FertileDistance.Value;
        MuscleStrength = body.GetOrgan<FinsOrgan>()?.Strength.Value ?? 0;
        TailLength = body.GetOrgan<TailOrgan>()?.Length.Value ?? 0;

        Eyes = [.. body.GetOrgans<EyeOrgan>().Select(eye => new Eye(eye))];
        Sensors = [.. Eyes.SelectMany(eye => eye.Sensors)];
        NeuronCount = body.GetOrgans<NeuronBase>().Count(neuron => !neuron.IsUseless);
        ConnectionCount = body.GetOrgans<ConnectionOrgan>().Count(connection => !connection.IsUseless);
    }

    /// <summary>
    /// A child of two sabpoles, going by the brains they have now.
    /// </summary>
    public static Anatomy ChildOf(World world, Sabpole mother, Sabpole father)
    {
        mother.Brain.NoteWhatToPassOn();
        father.Brain.NoteWhatToPassOn();

        return new(Phenotype.ChildOf(mother.Anatomy.Phenotype, father.Anatomy.Phenotype, world.MutationTypes, world.Randomness.AsRandom));
    }

    public Phenotype Phenotype { get; }

    /// <inheritdoc cref="Phenotype.Generation"/>
    public int Generation => Phenotype.Generation;

    public float Hue => Phenotype.Hue;

    /// <inheritdoc cref="SabpoleBody.AdultRadius"/>
    public float AdultRadius { get; }

    /// <inheritdoc cref="SabpoleBody.GrowthRate"/>
    public float GrowthRate { get; }

    /// <summary>
    /// How big it's born, by radius.
    /// </summary>
    public float BirthRadius { get; }

    /// <inheritdoc cref="SabpoleBody.EatingEfficiency"/>
    public float EatingEfficiency { get; }

    /// <summary>
    /// How much energy it can hold for its size, as a multiple of <see cref="WorldRules.EnergyPerArea"/>. More makes it heavier
    /// (<see cref="WorldRules.StorageMass"/>), and costs its mother more to fill it up when it's born.
    /// </summary>
    public float EnergyStorage { get; }

    /// <inheritdoc cref="SabpoleBody.FertileDistance"/>
    public float FertileDistance { get; }

    /// <summary>
    /// How strong its fins are, as a multiple of <see cref="WorldRules.MaxSwimAcceleration"/>, or 0 without any. Swimming costs energy in
    /// proportion too. They stop it as well, less hard: see <see cref="WorldRules.FinStopping"/>.
    /// </summary>
    public float MuscleStrength { get; }

    /// <summary>
    /// How long its tail is, or 0 without one. Mostly it scales how hard it can turn deliberately, as a multiple of
    /// <see cref="WorldRules.MaxTurnAcceleration"/>. As a side effect, it also scales how strongly the tail turns it to face the way it is moving
    /// (<see cref="WorldRules.TailStabilityPerLength"/>). It helps it stop too: see <see cref="WorldRules.TailStopping"/>.
    /// </summary>
    public float TailLength { get; }

    public ImmutableArray<Eye> Eyes { get; }

    /// <summary>
    /// The IDs of every eye's rods and cones, in the order of <see cref="Eyes"/> and then of <see cref="Eye.Sensors"/>.
    /// </summary>
    public ImmutableArray<OrganId> Sensors { get; }

    /// <summary>
    /// How many neurons it has, not counting any that can't do anything.
    /// </summary>
    public int NeuronCount { get; }

    /// <summary>
    /// How many connections its brain has, not counting any to or from a neuron that can't do anything.
    /// </summary>
    public int ConnectionCount { get; }

    /// <summary>
    /// How heavy it is for its size: 1, and more the more energy it can hold.
    /// </summary>
    public float Density(World world) => 1 + (world.Rules.StorageMass * (EnergyStorage - 1));

    /// <summary>
    /// How complex it is, as how many parts it has: every neuron, eye's rods and cone, and fins and
    /// a tail if it has them. What eyes have counts for more the more eyes there are, as they do for
    /// <see cref="EyeBurden"/>.
    /// </summary>
    public float Complexity(World world)
    {
        // Shared out evenly, so that it doesn't matter which eye came first.
        var perSensor = Eyes.IsEmpty ? 0 : EyeBurden(world) / Eyes.Length;

        return NeuronCount + (Sensors.Length * perSensor) + (MuscleStrength > 0 ? 1 : 0) + (TailLength > 0 ? 1 : 0);
    }

    /// <summary>
    /// How much its eyes cost it, as a multiple of what one eye would: each counts for
    /// <see cref="WorldRules.EyeCostGrowth"/> times as much as the one before.
    /// </summary>
    public float EyeBurden(World world)
    {
        var (total, next) = (0f, 1f);
        for (var i = 0; i < Eyes.Length; i++)
        {
            total += next;
            next *= world.Rules.EyeCostGrowth;
        }

        return total;
    }

    /// <summary>
    /// How genetically different it is from another: how many mutations only one of them has, times
    /// <see cref="FixedForNow.MutationDistance"/>.
    /// </summary>
    /// <remarks>
    /// Only a stand-in. Mutations of different types are meant to count for different amounts, and the values of genes to count a little too.
    /// </remarks>
    public float DistanceTo(Anatomy other, World world)
        => Phenotype.Mutations.CountDifferences(other.Phenotype.Mutations) * world.FixedForNow.MutationDistance;
}
