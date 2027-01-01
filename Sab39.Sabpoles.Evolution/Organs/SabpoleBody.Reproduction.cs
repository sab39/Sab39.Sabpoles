using System.Numerics;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

// Mating, pregnancy and birth.
public sealed partial class SabpoleBody
{
    private ReproductionSettings reproductionRules => sabpole.World.Get<ReproductionSettings>();

    public float WillingnessToFather => GetWillingness(sabpole.FatherOutput);
    public float WillingnessToMother => GetWillingness(sabpole.MotherOutput);

    /// <summary>
    /// What being willing to mate costs, as a fraction of what it's exerting itself does.
    /// </summary>
    public float WillingnessCost => reproductionRules.MatingWillingnessCost * ((WillingnessToFather + WillingnessToMother) / 2);

    /// <summary>
    /// Whether it's full grown: within <see cref="ReproductionSettings.AdulthoodFraction"/> of its adult
    /// size, since growth only ever approaches it. Nothing mates before then.
    /// </summary>
    public bool IsAdult => sabpole.Radius >= AdultRadius.Value * reproductionRules.AdulthoodFraction;

    /// <summary>
    /// How long until it can try to father again, in seconds.
    /// </summary>
    [State]
    public float FatheringCooldown { get; private set; }

    /// <summary>
    /// How long until it can try to mother again, in seconds.
    /// </summary>
    [State]
    public float MotheringCooldown { get; private set; }

    /// <summary>
    /// Whether it can try to father now: grown, not cooling down from the last try or a birth, and
    /// not pregnant.
    /// </summary>
    public bool CanTryToFather => IsAdult && FatheringCooldown <= 0 && Pregnancy is null;

    /// <summary>
    /// Whether it can try to mother now: grown, not cooling down from the last try or a birth, and
    /// not pregnant.
    /// </summary>
    public bool CanTryToMother => IsAdult && MotheringCooldown <= 0 && Pregnancy is null;

    /// <summary>
    /// Whether it can try to mate in either role now.
    /// </summary>
    public bool CanTryToMate => CanTryToFather || CanTryToMother;

    /// <summary>
    /// How ready it is to father on contact, which is just the chance that it tries: how willing it is times
    /// how full of energy it is, what's in its stomach included, or 0 while it can't try at all, during the cooldown or while pregnant.
    /// </summary>
    public float ReadinessToFather => CanTryToFather ? WillingnessToFather * sabpole.ReserveFraction : 0;

    /// <summary>
    /// How ready it is to mother on contact, as for <see cref="ReadinessToFather"/>.
    /// </summary>
    public float ReadinessToMother => CanTryToMother ? WillingnessToMother * sabpole.ReserveFraction : 0;

    // What it senses or feels of things that have just happened: 1 at the time, fading to 0.

    /// <summary>
    /// How it feels about mating, from -1 to 1: 1 the moment it works and -1 the moment it fails, fading to
    /// nothing.
    /// </summary>
    [State]
    public float MatingFeeling { get; private set; }

    /// <summary>
    /// Whether another sabpole has bumped into it lately, or it into them.
    /// </summary>
    [State]
    public float Bump { get; private set; }

    /// <summary>
    /// Whether another sabpole has lately tried to mate with it, and nothing came of it.
    /// </summary>
    [State]
    public float Advance { get; private set; }

    void ITouchingOrgan.Touch(Sabpole sabpole, Sabpole other) => Bump = 1;

    /// <summary>
    /// Another sabpole has just tried to mate with it, and nothing came of it.
    /// </summary>
    internal void NoteAdvance() => Advance = 1;

    /// <summary>
    /// Carries any child, and gets over whatever's happened to it.
    /// </summary>
    private void CarryOn(float seconds)
    {
        // It waits while its mother's asleep.
        if (Pregnancy is { } pregnancy && !sabpole.IsAsleep) sabpole.PayForChild(EnergyUse.Pregnancy, pregnancy.Advance(seconds, sabpole));

        FatheringCooldown = float.Max(0, FatheringCooldown - seconds);
        MotheringCooldown = float.Max(0, MotheringCooldown - seconds);
        MatingFeeling *= float.Exp(-seconds / reproductionRules.MatingFeelingMemory);

        var lasting = float.Exp(-seconds / sabpole.World.Get<BrainSettings>().EventMemory);
        Bump *= lasting;
        Advance *= lasting;
        reachingFood *= lasting;
        birthFeeling *= lasting;
        hurting *= lasting;

        Mothering?.Advance(seconds);
        FatheredBy?.Advance(seconds);
        UnpairedFathering?.Advance(seconds);
    }

    /// <summary>
    /// Takes in what it decided about mating and what came of it. If it tried, it pays once, whichever roles
    /// it tried, much less if nothing came of it, and feels good or bad about it.
    /// </summary>
    /// <remarks>
    /// Either way it waits before deciding again about each role, longer after trying to father. Two that
    /// are jostling touch many times a second, so without the wait even a small chance would soon come up.
    /// If it conceived, pregnancy and then birth keep it from mothering for longer.
    /// </remarks>
    internal void NoteDecision(Mating.State state, bool worked)
    {
        var rules = reproductionRules;
        FatheringCooldown = float.Max(FatheringCooldown, state.TriesToFather ? rules.FatheringCooldown : rules.MatingDecisionInterval);
        MotheringCooldown = float.Max(MotheringCooldown, rules.MatingDecisionInterval);

        if (!state.Tries) return;

        sabpole.Pay(EnergyUse.Mating, (worked ? rules.MatingCostFraction : rules.FailedMatingCostFraction) * sabpole.Capacity);
        MatingFeeling = worked ? 1 : -1;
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

    internal void SignalMothering(Sabpole partner) => Mothering = new(GetLocalAngleTowards(partner), sabpole.Hue);

    internal void SignalFatheredBy(Sabpole father) => FatheredBy = new(GetLocalAngleTowards(father), father.Hue);

    internal void SignalUnpairedFathering(Sabpole partner)
    {
        var offset = Torus.Offset(sabpole.Position, partner.Position);
        var direction = offset.LengthSquared() > 0 ? Vector2.Normalize(offset) : Vector2.UnitX;

        UnpairedFathering = new(sabpole.Position + (direction * sabpole.Radius * 0.9f), direction, sabpole.Radius);
    }

    /// <summary>
    /// The direction of <paramref name="other"/> relative to the way this one is facing.
    /// </summary>
    private float GetLocalAngleTowards(Sabpole other)
    {
        var offset = Torus.Offset(sabpole.Position, other.Position);
        return float.Atan2(offset.Y, offset.X) - sabpole.Rotation;
    }

    // Pregnancy and birth.

    public Pregnancy? Pregnancy { get; internal set; }

    /// <param name="child">Who the child will be.</param>
    /// <param name="distance">How different the child is from its mother: see <see cref="GeneticDistance"/>.</param>
    internal void Conceive(Phenotype child, float distance) => Pregnancy = new(sabpole.World, child, distance);

    /// <summary>
    /// Whether it gives birth now: see <see cref="Pregnancy.IsDue"/>. Never while it's asleep.
    /// </summary>
    public bool IsDueToGiveBirth => !sabpole.IsAsleep && (Pregnancy?.IsDue(sabpole) ?? false);

    /// <summary>
    /// The child, as big as it grew, with the energy its mother gives it. The mother pays the cost of
    /// birth, made dearer by her age and by how complex the child is, and then fills the child up, or
    /// gives it all she has left if that isn't enough, which kills her. All of it comes out of her stomach first. If the child is very different from her, not all of that
    /// gets to it, or if it's different enough, none does, and it doesn't live.
    /// </summary>
    /// <returns>The child, and how much of the energy she gave it was lost.</returns>
    public (Sabpole Child, float Lost) GiveBirth()
    {
        var pregnancy = Pregnancy ?? throw new InvalidOperationException("Not pregnant.");
        Pregnancy = null;
        FatheringCooldown = float.Max(FatheringCooldown, reproductionRules.CooldownAfterBirth);
        MotheringCooldown = reproductionRules.CooldownAfterBirth;

        sabpole.PayForChild(EnergyUse.Birth, pregnancy.DeliveryCost);

        var given = sabpole.GiveUp(pregnancy.ChildCapacity);
        sabpole.Mothered++;
        sabpole.DiedGivingBirth = sabpole.IsDead;
        birthFeeling = 1;

        var received = given * pregnancy.Viability;
        return (new(sabpole.World, pregnancy.Child, pregnancy.FetusRadius, received), given - received);
    }
}
