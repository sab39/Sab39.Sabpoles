using Sab39.Sabpoles.Evolution.Healing;
using Sab39.Sabpoles.Evolution.Smell;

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
    /// How much it still feels being hurt lately: up to 1, fading to 0.
    /// </summary>
    [State]
    private float hurting { get; set; }

    /// <summary>
    /// How fast it's healing, from 0 for not at all to 1 for as fast as it can.
    /// </summary>
    [State]
    private float healing { get; set; }

    /// <summary>
    /// It's just lost this much of the health it could have at its age.
    /// </summary>
    internal void NoteHurt(float lost) => hurting = float.Min(1, hurting + (lost / sabpole.World.Get<HealthSettings>().WorstHurt));

    internal void NoteHealing(float speed) => healing = speed;

    /// <summary>
    /// How much worse than usual being badly hurt feels for as long as it lasts, on top of <see cref="Satisfaction"/>: nothing up to <see cref="HealthSettings.AgonizingInjury"/>.
    /// </summary>
    public float Agony
    {
        get
        {
            var rules = sabpole.World.Get<HealthSettings>();
            var beyond = sabpole.Injury - rules.AgonizingInjury;
            return beyond > 0 ? rules.AgonyDissatisfaction * beyond / (1 - rules.AgonizingInjury) : 0;
        }
    }

    /// <summary>
    /// Its senses of smell, which never change once it's alive.
    /// </summary>
    private ScentOrganBase[] scents => field ??= [.. this.GetOrgans<ScentOrganBase>()];

    /// <summary>
    /// How satisfied it is, from -1 to 1, before it's compared with usual: what learning runs on. It goes by the same things for every sabpole. Eating, getting to
    /// where it could, mating, giving birth, healing, having a child growing inside, and smelling what it has a use for feel good. Starving, failing to mate, being hurt, and not having the energy for the child to grow
    /// feel bad.
    /// </summary>
    public float Satisfaction
    {
        get
        {
            var rules = sabpole.World.Get<SatisfactionSettings>();

            var mating = MatingFeeling * (MatingFeeling > 0 ? rules.MatingSatisfaction : rules.FailedMatingDissatisfaction);
            var starving = float.Max(0, 1 - (sabpole.EnergyFraction / rules.StarvingBelow));

            var health = sabpole.World.Get<HealthSettings>();
            var wellbeing = (healing * health.HealingSatisfaction) - (hurting * health.HurtDissatisfaction) - (sabpole.Injury * health.InjuredDissatisfaction);

            var pregnancy = 0f;
            if (Pregnancy is { } child)
            {
                var readiness = child.GetReadiness(sabpole);
                pregnancy = (readiness * rules.PregnancySatisfaction) - ((1 - readiness) * rules.StalledPregnancyDissatisfaction);
            }

            var smelling = 0f;
            foreach (var scent in scents) smelling += scent.GetSatisfaction(sabpole);

            var total = (EatingSpeed * rules.EatingSatisfaction)
                + (reachingFood * rules.ReachingFoodSatisfaction)
                + (birthFeeling * rules.BirthSatisfaction)
                + mating
                + pregnancy
                + wellbeing
                + smelling
                - (starving * rules.StarvingDissatisfaction);

            return float.Clamp(total, -1, 1);
        }
    }
}
