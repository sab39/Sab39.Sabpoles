using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Makes sure that a child gets any organ that both of its parents have, even if they got it from different mutations.
/// </summary>
/// <remarks>
/// Each of those mutations is only inherited half the time, so otherwise a quarter of children would have neither.
///
/// It goes by which mutations added each organ, and which others say they undo those. It can't foresee everything that a mutation might do to a body it didn't happen to, so
/// once in a while a child can still end up without one.
/// </remarks>
internal static class SharedOrgans
{
    /// <summary>
    /// How many times to go through them all, since keeping one can mean losing what another came from.
    /// </summary>
    private const int MostPasses = 3;

    /// <summary>
    /// The same mutations, with at least one that adds each organ that both parents have, and none that undoes that.
    /// </summary>
    /// <param name="inherited">What the child would have inherited.</param>
    /// <param name="mother">One parent.</param>
    /// <param name="father">The other.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public static MutationSet Keep(MutationSet inherited, Phenotype mother, Phenotype father, Random random)
    {
        // Built-in organs aren't from any mutation. Outer organs come before what's in them.
        var shared = (from organ in mother.Body.GetOrgans<IOrgan>()
                      where father.Body.Find(organ.Id) is not null
                      let adders = mother.Body.GetAddedBy(organ.Id).Union(father.Body.GetAddedBy(organ.Id)).ToList()
                      where adders.Count > 0 && !adders.Exists(id => mother.Mutations.Contains(id) && father.Mutations.Contains(id) && IsLive(inherited, id))
                      select adders).ToList();
        if (shared.Count == 0) return inherited;

        var either = mother.Mutations.Mutations.Concat(father.Mutations.Mutations).DistinctBy(mutation => mutation.Id).ToDictionary(mutation => mutation.Id);

        for (var pass = 0; pass < MostPasses; pass++)
        {
            var hasChanged = false;
            foreach (var adders in shared)
            {
                if (adders.Exists(id => IsLive(inherited, id))) continue;

                // Whatever undoes it is only in the other parent, so the child needn't have had that anyway.
                var kept = adders[random.Next(adders.Count)];
                inherited = new(inherited.Mutations.Where(mutation => !Undoes(mutation, kept)).Append(either[kept]));
                hasChanged = true;
            }

            if (!hasChanged) break;
        }

        return inherited;
    }

    /// <summary>
    /// Whether a mutation is there and nothing undoes it.
    /// </summary>
    private static bool IsLive(MutationSet mutations, MutationId id) => mutations.Contains(id) && !mutations.Mutations.Any(mutation => Undoes(mutation, id));

    private static bool Undoes(IMutation mutation, MutationId id) => mutation is IUndoingMutation undoing && undoing.Undone.Contains(id);
}
