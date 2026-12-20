using System.Numerics;

using Sab39.Sabric.Engine;
using Sab39.Sabric.Engine.Aether;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The arena: a pacman-unbounded topological donut, where leaving through any edge brings you back
/// in through the opposite one.
/// </summary>
public sealed class SabpolesSpace(GameSessionBase session) : AetherSpace(session)
{
    /// <summary>
    /// How big the arena is, with (0,0) at its top left corner and Y increasing downwards.
    /// </summary>
    /// <remarks>
    /// The UI takes its viewBox from here rather than the two of them agreeing by coincidence.
    /// </remarks>
    public static Vector2 WorldSize => new(300, 200);

    /// <summary>
    /// Fills the arena with a starting population and half the plants it can hold.
    /// </summary>
    public void Populate()
    {
        for (var i = 0; i < WorldRules.StartingPopulation; i++) Add(NewFounder());
        for (var i = 0; i < WorldRules.MaxPlants / 2; i++) Add(NewPlant());
    }

    /// <summary>
    /// One of the starting population: a random colour, but otherwise much like the others, so
    /// that the founders are mostly fertile with each other. Part grown and part fed.
    /// </summary>
    private static Sabpole NewFounder()
    {
        var genome = Genome.Create(gene => gene switch
        {
            _ when gene == Genes.Hue => Randomness.NextBetween(gene.Min, gene.Max),
            _ when gene == Genes.AdultRadius => Randomness.NextBetween(3.5f, 4.5f),
            _ when gene == Genes.GrowthRate => Randomness.NextBetween(0.12f, 0.18f),
            _ => throw new InvalidOperationException($"No founding value for {gene.Name}."),
        });

        var radius = genome.AdultRadius * Randomness.NextBetween(0.6f, 1);
        var energy = WorldRules.EnergyPerArea * Growth.Area(radius) * Randomness.NextBetween(0.5f, 1);

        return Swimming(new(genome, radius, energy) { Position = RandomPosition() });
    }

    private static Plant NewPlant() => new() { Position = RandomPosition() };

    private static Vector2 RandomPosition() => new Vector2(Random.Shared.NextSingle(), Random.Shared.NextSingle()) * WorldSize;

    /// <summary>
    /// Sets a sabpole swimming in a random direction.
    /// </summary>
    private static Sabpole Swimming(Sabpole sabpole)
    {
        var heading = Random.Shared.NextSingle() * float.Tau;

        sabpole.Rotation = heading;
        sabpole.Velocity = Heading(heading) * WorldRules.SwimSpeed;

        return sabpole;
    }

    private static Vector2 Heading(float angle)
    {
        var (sin, cos) = float.SinCos(angle);
        return new(cos, sin);
    }

    /// <summary>
    /// Time owed to plant growth that hasn't added up to a whole plant yet, in plants.
    /// </summary>
    private float plantsDue;

    /// <remarks>
    /// After base, which is where the world steps and the objects are synced back out of it, so
    /// everything here works on settled state and can add and remove objects freely. What it writes
    /// is pushed to the bodies at the start of the next advance.
    /// </remarks>
    protected override void OnAdvance(long delta)
    {
        base.OnAdvance(delta);

        var seconds = delta / 1000f;

        // Snapshotted, because births and deaths change the list it came from.
        foreach (var sabpole in GameObjects.OfType<Sabpole>().ToList()) Live(sabpole, seconds);

        GrowPlants(seconds);

        foreach (var obj in GameObjects) obj.Position = Wrap(obj.Position);
    }

    private void Live(Sabpole sabpole, float seconds)
    {
        sabpole.Live(seconds);

        if (sabpole.IsDueToGiveBirth) Add(Born(sabpole, sabpole.GiveBirth()));

        if (sabpole.IsDead)
        {
            Remove(sabpole);
            return;
        }

        KeepSwimming(sabpole);
    }

    /// <summary>
    /// Places a newborn just behind its mother, swimming off in a direction of its own.
    /// </summary>
    private static Sabpole Born(Sabpole mother, Sabpole child)
    {
        child.Position = mother.Position - (Heading(mother.Rotation) * (mother.Radius + child.Radius));
        return Swimming(child);
    }

    /// <summary>
    /// Holds a sabpole at swimming speed, facing the way it is going.
    /// </summary>
    /// <remarks>
    /// A collision changes its direction and its speed; only the direction is kept. A head-on stop
    /// leaves no direction to keep, so it carries on the way it was facing.
    /// </remarks>
    private static void KeepSwimming(Sabpole sabpole)
    {
        var direction = sabpole.Velocity.LengthSquared() > 0.0001f
            ? Vector2.Normalize(sabpole.Velocity)
            : Heading(sabpole.Rotation);

        sabpole.Velocity = direction * WorldRules.SwimSpeed;
        sabpole.Rotation = float.Atan2(direction.Y, direction.X);
    }

    private void GrowPlants(float seconds)
    {
        var plants = GameObjects.OfType<Plant>().Count();
        if (plants >= WorldRules.MaxPlants)
        {
            this.plantsDue = 0;
            return;
        }

        this.plantsDue += WorldRules.PlantsPerSecond * seconds;

        while (this.plantsDue >= 1 && plants < WorldRules.MaxPlants)
        {
            Add(NewPlant());
            this.plantsDue--;
            plants++;
        }
    }

    /// <remarks>
    /// Guarded on IsAttached because an earlier collision in the same advance may already have
    /// eaten the plant, or a death taken the sabpole out.
    /// </remarks>
    protected override void OnCollision(CollisionInfo collision)
    {
        if (!collision.First.IsAttached || !collision.Second.IsAttached) return;

        switch (collision.First, collision.Second)
        {
            case (Sabpole sabpole, Plant plant): Eat(sabpole, plant); break;
            case (Plant plant, Sabpole sabpole): Eat(sabpole, plant); break;
            case (Sabpole first, Sabpole second): Mating.Attempt(first, second); break;
        }
    }

    private void Eat(Sabpole sabpole, Plant plant)
    {
        sabpole.Eat(plant);
        Remove(plant);
    }

    private static Vector2 Wrap(Vector2 position)
        => new(Wrap(position.X, WorldSize.X), Wrap(position.Y, WorldSize.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
