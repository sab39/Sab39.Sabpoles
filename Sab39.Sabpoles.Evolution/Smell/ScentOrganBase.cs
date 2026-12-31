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
    protected internal abstract void Smell(Sabpole sabpole);

    // What they cost. Every sense of smell counts together.

    public static Type CostGroup => typeof(ScentOrganBase);

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
        => new(context.World.Get<BodySettings>().RestingCostPerArea * context.World.Get<ScentSettings>().ScentUpkeep * context.Organs.Count);
}
