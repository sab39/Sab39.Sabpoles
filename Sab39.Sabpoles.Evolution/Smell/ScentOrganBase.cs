using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// What senses of smell have in common: each smells one thing, and has a <see cref="ScentDirectionReceptor"/> and a <see cref="ScentStrengthReceptor"/> for it.
/// </summary>
public abstract class ScentOrganBase(OrganContext context) : OrganBase<SabpoleBody>(context)
{
    /// <summary>
    /// How strong the smell was the last time its sabpole smelt, from 0 to 1.
    /// </summary>
    public float Strength { get; protected set; }

    /// <summary>
    /// Which way it was coming from then, in the world, however long that is, or zero if it wasn't coming from any way in particular.
    /// </summary>
    public Vector2 Source { get; protected set; }

    /// <summary>
    /// Works out <see cref="Strength"/> and <see cref="Source"/> as they are now.
    /// </summary>
    protected abstract void Smell(Sabpole sabpole);

    /// <summary>
    /// Smells, and notices whether that's stronger than it was lately.
    /// </summary>
    /// <param name="sabpole">Whose nose it is.</param>
    /// <param name="seconds">How long it's been since it last did.</param>
    internal void Smell(Sabpole sabpole, float seconds)
    {
        Smell(sabpole);

        var memory = sabpole.World.Get<ScentSettings>().ScentMemory;
        var lately = LatelyStrength ?? Strength;
        this.rise = float.Max(0, Strength - lately) / memory;
        LatelyStrength = float.Lerp(Strength, lately, float.Exp(-seconds / memory));
    }

    /// <summary>
    /// How strong the smell's been lately, on average, or null if it's never smelt yet.
    /// </summary>
    [State]
    public float? LatelyStrength { get; private set; }

    /// <summary>
    /// How much stronger it was getting each second, or 0 if it was getting weaker.
    /// </summary>
    private float rise;

    /// <summary>
    /// How good what it smells feels: see <see cref="ScentSettings.ScentSatisfaction"/> and <see cref="ScentSettings.RisingScentSatisfaction"/>.
    /// </summary>
    internal float GetSatisfaction(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<ScentSettings>();
        var feeling = (Strength * rules.ScentSatisfaction) + (float.Min(1, this.rise / rules.FastScentRise) * rules.RisingScentSatisfaction);

        return feeling > 0 ? feeling * GetAppeal(sabpole) : 0;
    }

    /// <summary>
    /// How much use what it smells is to its sabpole now, from 0 to 1, for how good that feels.
    /// </summary>
    protected virtual float GetAppeal(Sabpole sabpole) => 1;

    // What they cost. Every sense of smell counts together.

    public static Type CostGroup => typeof(ScentOrganBase);

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
        => new(context.World.Get<BodySettings>().RestingCostPerArea * context.World.Get<ScentSettings>().ScentUpkeep * context.Organs.Count);
}
