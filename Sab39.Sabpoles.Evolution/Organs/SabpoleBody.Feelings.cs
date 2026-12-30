namespace Sab39.Sabpoles.Evolution.Organs;

// What feels good and bad.
public sealed partial class SabpoleBody
{
    /// <summary>
    /// How much it still feels getting to where it could eat: 1 at the time, fading to 0.
    /// </summary>
    [State]
    private float reachingFood { get; set; }

    /// <summary>
    /// How much it still feels giving birth, in the same way.
    /// </summary>
    [State]
    private float birthFeeling { get; set; }

    /// <summary>
    /// How satisfied it is, from -1 to 1, before it's compared with usual: what learning runs on. It goes by the same things for every sabpole. Eating, getting to
    /// where it could, mating, giving birth and having a child growing inside feel good. Starving, failing to mate, and not having the energy for the child to grow
    /// feel bad.
    /// </summary>
    public float Satisfaction
    {
        get
        {
            var rules = sabpole.World.Get<SatisfactionSettings>();

            var mating = MatingFeeling * (MatingFeeling > 0 ? rules.MatingSatisfaction : rules.FailedMatingDissatisfaction);
            var starving = float.Max(0, 1 - (sabpole.EnergyFraction / rules.StarvingBelow));

            var pregnancy = 0f;
            if (Pregnancy is { } child)
            {
                var pace = child.Pace(sabpole.Energy, sabpole.CostFactor);
                pregnancy = (pace * rules.PregnancySatisfaction) - ((1 - pace) * rules.StalledPregnancyDissatisfaction);
            }

            var total = (EatingSpeed * rules.EatingSatisfaction)
                + (reachingFood * rules.ReachingFoodSatisfaction)
                + (birthFeeling * rules.BirthSatisfaction)
                + mating
                + pregnancy
                - (starving * rules.StarvingDissatisfaction);

            return float.Clamp(total, -1, 1);
        }
    }
}
