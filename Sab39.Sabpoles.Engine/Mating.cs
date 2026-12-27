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
    /// How likely a sabpole was to try each role the moment it bumped into another, and whether it did.
    /// </summary>
    public sealed record State(float ReadinessToFather, float ReadinessToMother, bool TriesToFather, bool TriesToMother)
    {
        public bool Tries => TriesToFather || TriesToMother;

        /// <summary>
        /// Makes up a sabpole's mind, by chance, about each role separately. It can be put off mothering by how
        /// different the other is: see <see cref="WorldRules.DistantMotheringReluctance"/>.
        /// </summary>
        internal static State Decide(Sabpole sabpole, Lazy<Match> match)
        {
            var world = sabpole.World;
            var (father, mother) = (sabpole.ReadinessToFather, sabpole.ReadinessToMother);

            // How different they are only if it matters, since it's slow to work out.
            var triesToFather = world.Randomness.Chance(father);
            var triesToMother = world.Randomness.Chance(mother)
                && !world.Randomness.Chance(world.Rules.DistantMotheringReluctance * Infertility(sabpole.Genome, match.Value.Distance));

            return new(father, mother, triesToFather, triesToMother);
        }

        /// <summary>
        /// The state of one that never got as far as deciding.
        /// </summary>
        internal static State Undecided(Sabpole sabpole) => new(sabpole.ReadinessToFather, sabpole.ReadinessToMother, false, false);
    }

    /// <summary>
    /// The brains two sabpoles would pass on now, and how different that makes them.
    /// </summary>
    internal sealed record Match(BrainBlueprint FirstSeed, BrainBlueprint SecondSeed, float Distance)
    {
        public static Match Between(Sabpole first, Sabpole second)
        {
            var (firstSeed, secondSeed) = (first.Brain.Seed(), second.Brain.Seed());
            return new(firstSeed, secondSeed, Genome.Distance(first.World, first.Genome, firstSeed, second.Genome, secondSeed));
        }
    }

    /// <summary>
    /// What came of two sabpoles bumping into each other, and what each had decided.
    /// </summary>
    public sealed record Result(Outcome Outcome, State First, State Second);

    /// <summary>
    /// Each decides, by chance, whether to try to father and whether to try to mother. If between them
    /// they make a mother and a father, the mother conceives - unless they are too different to be
    /// fertile. Each that tried pays for it, much less if nothing came of it, and feels good or bad about
    /// it. Neither tries at all unless both are full grown.
    /// </summary>
    /// <remarks>
    /// Where either could be the mother, the choice is random but weighted by how ready each is to be,
    /// so equally keen pairs are a coin toss.
    /// </remarks>
    public static Result Attempt(Sabpole first, Sabpole second)
    {
        // A juvenile is off limits, even to an adult willing to try.
        if (!first.IsAdult || !second.IsAdult) return new(Outcome.NeitherTried, State.Undecided(first), State.Undecided(second));

        Lazy<Match> match = new(() => Match.Between(first, second));
        var (firstState, secondState) = (State.Decide(first, match), State.Decide(second, match));
        var outcome = Pair(first, firstState, second, secondState, match);

        first.NoteDecision(firstState, outcome is Outcome.Conceived);
        second.NoteDecision(secondState, outcome is Outcome.Conceived);

        if (outcome is not Outcome.Conceived)
        {
            if (firstState.Tries) second.NoteAdvance();
            if (secondState.Tries) first.NoteAdvance();
        }

        return new(outcome, firstState, secondState);
    }

    private static Outcome Pair(Sabpole first, State firstState, Sabpole second, State secondState, Lazy<Match> match)
    {
        var world = first.World;

        var firstCanMother = firstState.TriesToMother && secondState.TriesToFather;
        var secondCanMother = secondState.TriesToMother && firstState.TriesToFather;

        if (!firstCanMother && !secondCanMother)
        {
            if (firstState.Tries) SignalUnpaired(first, second, firstState);
            if (secondState.Tries) SignalUnpaired(second, first, secondState);
            return firstState.Tries || secondState.Tries ? Outcome.Unpaired : Outcome.NeitherTried;
        }

        var isFirstMother = firstCanMother && secondCanMother
            ? world.Randomness.Chance(firstState.ReadinessToMother / (firstState.ReadinessToMother + secondState.ReadinessToMother))
            : firstCanMother;
        var (mother, father) = isFirstMother ? (first, second) : (second, first);

        mother.SignalMothering(father);
        mother.SignalFatheredBy(father);

        var (firstSeed, secondSeed, distance) = match.Value;
        if (world.Randomness.Chance(Infertility(mother.Genome, distance))) return Outcome.Infertile;

        var (motherSeed, fatherSeed) = isFirstMother ? (firstSeed, secondSeed) : (secondSeed, firstSeed);

        var child = Genome.Cross(world, mother.Genome, motherSeed, father.Genome, fatherSeed);
        mother.Conceive(child, Genome.Distance(world, mother.Genome, motherSeed, child, child.Brain));
        father.Fathered++;
        return Outcome.Conceived;
    }

    /// <summary>
    /// The chance that a mother is infertile with a father this different from her: in proportion to how different he is, and
    /// certain from her <see cref="Genes.FertileDistance"/> on.
    /// </summary>
    /// <param name="mother">The one that would be the mother. The father's own gene makes no difference.</param>
    /// <param name="distance">See <see cref="Genome.Distance"/>.</param>
    public static float Infertility(Genome mother, float distance) => float.Min(1, distance / mother.FertileDistance);

    /// <summary>
    /// Shows a try that found no partner for it: only one role, and if it tried both, the one it was
    /// readiest for, or a coin toss between equally ready ones.
    /// </summary>
    private static void SignalUnpaired(Sabpole sabpole, Sabpole partner, State state)
    {
        var (mother, father) = (state.ReadinessToMother, state.ReadinessToFather);
        var asMother = state.TriesToMother && (!state.TriesToFather || mother > father || (mother == father && sabpole.World.Randomness.Chance(0.5f)));

        if (asMother) sabpole.SignalMothering(partner); else sabpole.SignalUnpairedFathering(partner);
    }
}
