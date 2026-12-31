using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Reproduction;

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
        /// different the other is: see <see cref="ReproductionSettings.DistantMotheringReluctance"/>.
        /// </summary>
        internal static State Decide(Sabpole sabpole, Lazy<float> distance)
        {
            var world = sabpole.World;
            var (father, mother) = (sabpole.Body.ReadinessToFather, sabpole.Body.ReadinessToMother);

            // How different they are only if it matters, since it takes a while to work out.
            var triesToFather = world.Randomness.Chance(father);
            var triesToMother = world.Randomness.Chance(mother)
                && !world.Randomness.Chance(world.Get<ReproductionSettings>().DistantMotheringReluctance * GetInfertility(world, sabpole.Body, distance.Value));

            return new(father, mother, triesToFather, triesToMother);
        }

        /// <summary>
        /// The state of one that never got as far as deciding.
        /// </summary>
        internal static State Undecided(Sabpole sabpole) => new(sabpole.Body.ReadinessToFather, sabpole.Body.ReadinessToMother, false, false);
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
        if (!first.Body.IsAdult || !second.Body.IsAdult) return new(Outcome.NeitherTried, State.Undecided(first), State.Undecided(second));

        Lazy<float> distance = new(() => first.GetGeneticDistance(second));
        var (firstState, secondState) = (State.Decide(first, distance), State.Decide(second, distance));
        var outcome = Pair(first, firstState, second, secondState, distance);

        first.Body.NoteDecision(firstState, outcome is Outcome.Conceived);
        second.Body.NoteDecision(secondState, outcome is Outcome.Conceived);

        if (outcome is not Outcome.Conceived)
        {
            if (firstState.Tries) second.Body.NoteAdvance();
            if (secondState.Tries) first.Body.NoteAdvance();
        }

        return new(outcome, firstState, secondState);
    }

    private static Outcome Pair(Sabpole first, State firstState, Sabpole second, State secondState, Lazy<float> distance)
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

        mother.Body.SignalMothering(father);
        mother.Body.SignalFatheredBy(father);

        if (world.Randomness.Chance(GetInfertility(world, mother.Body, distance.Value))) return Outcome.Infertile;

        mother.Brain.NoteWhatToPassOn();
        father.Brain.NoteWhatToPassOn();

        var child = Phenotype.ChildOf(mother.Phenotype, father.Phenotype, world, world.Get<MutationSettings>().Types, world.Randomness.AsRandom);
        mother.Body.Conceive(child, GeneticDistance.Between(mother.Phenotype, child, world));
        father.Fathered++;
        return Outcome.Conceived;
    }

    /// <summary>
    /// The chance that a mother is infertile with a father this different from her: hardly any for one like her, half at her <see cref="SabpoleBody.HalfFertileDistance"/>, and soon nearly certain past that.
    /// How suddenly is <see cref="ReproductionSettings.FertilitySteepness"/>.
    /// </summary>
    /// <remarks>
    /// So that those in the same place can nearly all breed, but once two populations have grown apart they hardly mix, and can go on growing apart.
    /// </remarks>
    /// <param name="world">The world they're in.</param>
    /// <param name="mother">The one that would be the mother. The father's own gene makes no difference.</param>
    /// <param name="distance">See <see cref="GeneticDistance"/>.</param>
    public static float GetInfertility(World world, SabpoleBody mother, float distance) => 1 - float.Exp2(-float.Pow(distance / mother.HalfFertileDistance.Value, world.Get<ReproductionSettings>().FertilitySteepness));

    /// <summary>
    /// Shows a try that found no partner for it: only one role, and if it tried both, the one it was
    /// readiest for, or a coin toss between equally ready ones.
    /// </summary>
    private static void SignalUnpaired(Sabpole sabpole, Sabpole partner, State state)
    {
        var (mother, father) = (state.ReadinessToMother, state.ReadinessToFather);
        var asMother = state.TriesToMother && (!state.TriesToFather || mother > father || (mother == father && sabpole.World.Randomness.Chance(0.5f)));

        if (asMother) sabpole.Body.SignalMothering(partner); else sabpole.Body.SignalUnpairedFathering(partner);
    }
}
