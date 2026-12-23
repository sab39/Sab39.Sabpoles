using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What happens when two sabpoles bump into each other and either of them is in the mood.
/// </summary>
public static class Mating
{
    /// <summary>
    /// What came of two sabpoles bumping into each other.
    /// </summary>
    public enum Outcome { NeitherTried, Unpaired, Infertile, Conceived }

    /// <summary>
    /// How ready a sabpole was to mate the moment it bumped into another, before trying.
    /// </summary>
    public sealed record State(float ReadinessToFather, float ReadinessToMother, bool TriesToFather, bool TriesToMother)
    {
        public static State Of(Sabpole sabpole)
            => new(
                sabpole.ReadinessToFather,
                sabpole.ReadinessToMother,
                sabpole.WouldFather,
                sabpole.WouldMother);
    }

    /// <summary>
    /// Each that is willing to father or to mother tries, and pays for trying. If between them they
    /// make a mother and a father, the mother conceives - unless they are too different to be
    /// fertile. Neither tries at all unless both are full grown.
    /// </summary>
    /// <remarks>
    /// Where either could be the mother, the choice is random but weighted by how willing each is to be,
    /// so equally keen pairs are a coin toss.
    /// </remarks>
    public static Outcome Attempt(Sabpole first, Sabpole second)
    {
        // A juvenile is off limits, even to an adult willing to try.
        if (!first.IsAdult || !second.IsAdult) return Outcome.NeitherTried;

        // How willing each is, for the roles it tries.
        float? firstMothers = first.WouldMother ? first.WillingnessToMother : null;
        float? firstFathers = first.WouldFather ? first.WillingnessToFather : null;
        float? secondMothers = second.WouldMother ? second.WillingnessToMother : null;
        float? secondFathers = second.WouldFather ? second.WillingnessToFather : null;

        var firstTries = firstMothers is not null || firstFathers is not null;
        var secondTries = secondMothers is not null || secondFathers is not null;

        if (firstTries) first.PayForMating(firstFathers is not null, firstMothers is not null);
        if (secondTries) second.PayForMating(secondFathers is not null, secondMothers is not null);

        var firstCanMother = firstMothers is not null && secondFathers is not null;
        var secondCanMother = secondMothers is not null && firstFathers is not null;

        (Sabpole Mother, Sabpole Father)? pair = (firstCanMother, secondCanMother) switch
        {
            (true, true) => Randomness.Chance(firstMothers!.Value / (firstMothers.Value + secondMothers!.Value))
                ? (first, second)
                : (second, first),
            (true, false) => (first, second),
            (false, true) => (second, first),
            (false, false) => null,
        };

        if (pair is not (var mother, var father))
        {
            if (firstTries) SignalUnpaired(first, second, firstMothers, firstFathers);
            if (secondTries) SignalUnpaired(second, first, secondMothers, secondFathers);
            return firstTries || secondTries ? Outcome.Unpaired : Outcome.NeitherTried;
        }

        mother.SignalMothering(father);
        mother.SignalFatheredBy(father);

        var (motherSeed, fatherSeed) = (mother.Brain.Seed(), father.Brain.Seed());
        if (Randomness.Chance(Infertility(mother.Genome, motherSeed, father.Genome, fatherSeed))) return Outcome.Infertile;

        var child = Genome.Cross(mother.Genome, motherSeed, father.Genome, fatherSeed);
        mother.Conceive(child, Genome.Distance(mother.Genome, motherSeed, child, child.Brain));
        return Outcome.Conceived;
    }

    /// <summary>
    /// The chance that two would-be parents, passing on these brains, are infertile together: in
    /// proportion to how different they are.
    /// </summary>
    public static float Infertility(Genome first, BrainBlueprint firstBrain, Genome second, BrainBlueprint secondBrain)
        => float.Min(1, Genome.Distance(first, firstBrain, second, secondBrain) * WorldRules.InfertilityPerDifference);

    /// <summary>
    /// Shows a try that found no partner for it: only the role it was most willing for, and a coin toss
    /// between equally keen ones.
    /// </summary>
    private static void SignalUnpaired(Sabpole sabpole, Sabpole partner, float? mothers, float? fathers)
    {
        var asMother = (mothers, fathers) switch
        {
            (null, _) => false,
            (_, null) => true,
            ({ } m, { } f) when m == f => Randomness.Chance(0.5f),
            ({ } m, { } f) => m > f,
        };

        if (asMother) sabpole.SignalMothering(partner); else sabpole.SignalUnpairedFathering(partner);
    }
}
