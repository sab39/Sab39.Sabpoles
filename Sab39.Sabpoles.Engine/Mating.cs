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

        if (firstMothers is not null || firstFathers is not null) first.PayForMating();
        if (secondMothers is not null || secondFathers is not null) second.PayForMating();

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

        if (pair is not (var mother, var father)) return;

        var infertility = mother.Genome.DistanceTo(father.Genome) / WorldRules.InfertileDistance;
        if (Randomness.Chance(infertility)) return;

        mother.Conceive(Genome.Cross(mother.Genome, father.Genome));
    }
}
