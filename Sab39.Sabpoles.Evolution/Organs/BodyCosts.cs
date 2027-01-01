using Sab39.Sabpoles.Evolution.Sleep;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What a body costs to have and to use, added up over every type of organ in it.
/// </summary>
/// <remarks>
/// Each type is asked once for all of its organs: see <see cref="OrganCostContext"/>.
/// </remarks>
/// <param name="world">The world it's in.</param>
/// <param name="body">The body.</param>
/// <param name="sabpole">Whose it is, or null if it hasn't been born yet.</param>
public sealed class BodyCosts(World world, SabpoleBody body, Sabpole? sabpole)
{
    private readonly SabpoleBody body = body;

    private readonly (IOrganType Type, OrganCostContext Context)[] groups =
    [
        .. from organ in body.GetOrgans<IOrgan>().Prepend(body)
           where !organ.IsUseless && organ.Type.HasCosts
           group organ by organ.Type.CostGroup into same
           select (same.First().Type, new OrganCostContext(world, body, [.. same], sabpole)),
    ];

    /// <summary>
    /// How complex it is, as how many parts it has that count for something: see <see cref="IOrganType.GetComplexity"/>.
    /// </summary>
    public float Complexity
    {
        get
        {
            var total = 0f;
            foreach (var (type, context) in this.groups) total += type.GetComplexity(context);

            return total;
        }
    }

    /// <summary>
    /// How many times as heavy as usual it is for its size.
    /// </summary>
    public float Density
    {
        get
        {
            var density = 1f;
            foreach (var (type, context) in this.groups) density += type.GetExtraWeight(context);

            return density;
        }
    }

    /// <summary>
    /// Has a sabpole pay for having its body for so long, much less if it's asleep, and for whatever it's done with it since it last paid.
    /// </summary>
    /// <returns>What it's exerting itself cost, before its health made that dearer.</returns>
    public float Charge(Sabpole sabpole, float seconds)
    {
        var perAreaSecond = sabpole.Area * seconds;
        var grownSeconds = sabpole.GrownFraction * seconds;
        var kept = sabpole.IsAsleep ? sabpole.World.Get<SleepSettings>().SleepingUpkeep : 1;

        foreach (var (type, context) in this.groups)
        {
            var upkeep = type.GetUpkeep(context);
            var cost = ((upkeep.PerArea * perAreaSecond) + (upkeep.FullGrown * grownSeconds)) * kept;
            if (cost != 0) sabpole.Pay(type.UpkeepUse, cost);
        }

        var exertion = 0f;
        foreach (var (type, context) in this.groups)
        {
            var cost = type.TakeExertion(context) * sabpole.Area;
            if (cost == 0) continue;

            sabpole.Pay(type.ExertionUse, cost);
            exertion += cost;
        }

        return exertion;
    }

    /// <summary>
    /// What carrying it costs its mother a second before it's born, for each unit of the area it's grown to: all it would cost to have, and some of what it
    /// could spend on exerting itself.
    /// </summary>
    /// <param name="exertionShare">How much of that.</param>
    public float GetCarryingCost(float exertionShare)
    {
        var (perArea, fullGrown, exertion) = (0f, 0f, 0f);
        foreach (var (type, context) in this.groups)
        {
            var upkeep = type.GetUpkeep(context);
            perArea += upkeep.PerArea;
            fullGrown += upkeep.FullGrown;
            exertion += type.GetFullExertion(context);
        }

        return perArea + (fullGrown / Circle.Area(this.body.AdultRadius.Value)) + (exertionShare * exertion);
    }
}
