namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What happens when two sabpoles bump into each other and either of them is in the mood.
/// </summary>
public static class Mating
{
    /// <summary>
    /// Each that is willing to father or to mother tries, and pays for trying. If between them they
    /// make a mother and a father, the mother conceives - unless they are too different to be
    /// fertile.
    /// </summary>
    /// <remarks>
    /// Where either could be the mother, the choice is random but weighted by how far over the
    /// threshold each is for mothering, so equally keen pairs are a coin toss.
    /// </remarks>
    public static void Attempt(Sabpole first, Sabpole second)
    {
        var firstMothers = first.MatingExcess(first.WillingnessToMother);
        var firstFathers = first.MatingExcess(first.WillingnessToFather);
        var secondMothers = second.MatingExcess(second.WillingnessToMother);
        var secondFathers = second.MatingExcess(second.WillingnessToFather);

        var firstTries = firstMothers is not null || firstFathers is not null;
        var secondTries = secondMothers is not null || secondFathers is not null;

        if (firstTries) first.PayForMating();
        if (secondTries) second.PayForMating();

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
            return;
        }

        mother.SignalMothering(father);
        mother.SignalFatheredBy(father);

        var infertility = mother.Genome.DistanceTo(father.Genome) / WorldRules.InfertileDistance;
        if (Randomness.Chance(infertility)) return;

        mother.Conceive(Genome.Cross(mother.Genome, mother.Brain.Seed(), father.Genome, father.Brain.Seed()));
    }

    /// <summary>
    /// Shows a try that found no partner for it: only the role it was furthest over the threshold
    /// for, and a coin toss between equally keen ones.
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
