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
        internal static State Decide(Sabpole sabpole, float distance)
        {
            var world = sabpole.World;
            var (father, mother) = (sabpole.ReadinessToFather, sabpole.ReadinessToMother);

            var triesToFather = world.Randomness.Chance(father);
            var triesToMother = world.Randomness.Chance(mother)
                && !world.Randomness.Chance(world.Rules.DistantMotheringReluctance * Infertility(sabpole.Anatomy, distance));

            return new(father, mother, triesToFather, triesToMother);
        }

        /// <summary>
        /// The state of one that never got as far as deciding.
        /// </summary>
        internal static State Undecided(Sabpole sabpole) => new(sabpole.ReadinessToFather, sabpole.ReadinessToMother, false, false);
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

        var distance = first.Anatomy.DistanceTo(second.Anatomy, first.World);
        var (firstState, secondState) = (State.Decide(first, distance), State.Decide(second, distance));
        var outcome = Pair(first, firstState, second, secondState, distance);

        first.NoteDecision(firstState, outcome is Outcome.Conceived);
        second.NoteDecision(secondState, outcome is Outcome.Conceived);

        if (outcome is not Outcome.Conceived)
        {
            if (firstState.Tries) second.NoteAdvance();
            if (secondState.Tries) first.NoteAdvance();
        }

        return new(outcome, firstState, secondState);
    }

    private static Outcome Pair(Sabpole first, State firstState, Sabpole second, State secondState, float distance)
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

        if (world.Randomness.Chance(Infertility(mother.Anatomy, distance))) return Outcome.Infertile;

        var child = Anatomy.ChildOf(world, mother, father);
        mother.Conceive(child, mother.Anatomy.DistanceTo(child, world));
        father.Fathered++;
        return Outcome.Conceived;
    }

    /// <summary>
    /// The chance that a mother is infertile with a father this different from her: in proportion to how different he is, and
    /// certain from her <see cref="Anatomy.FertileDistance"/> on.
    /// </summary>
    /// <param name="mother">The one that would be the mother. The father's own gene makes no difference.</param>
    /// <param name="distance">See <see cref="Anatomy.DistanceTo"/>.</param>
    public static float Infertility(Anatomy mother, float distance) => float.Min(1, distance / mother.FertileDistance);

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
