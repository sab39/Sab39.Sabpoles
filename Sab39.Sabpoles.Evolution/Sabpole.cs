using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// A placeholder for a sabpole, for trying out how evolution works. In the end it has to be merged somehow with the engine's.
/// </summary>
public sealed class Sabpole(MutationSet mutations)
{
    public MutationSet Mutations { get; } = mutations;

    public SabpoleBody Body { get; } = mutations.CreateBody();

    /// <summary>
    /// A new child, with mutations inherited from both parents and maybe some new ones.
    /// </summary>
    /// <remarks>
    /// Each organ the child would have from what it inherits gets a chance at each type of mutation, one after another, so each
    /// new mutation sees what those before it did. Organs that are themselves new don't get a chance until the next generation.
    /// </remarks>
    /// <param name="mother">One parent.</param>
    /// <param name="father">The other.</param>
    /// <param name="types">Every type of mutation there is. What order they're in matters to repeating a run.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public static Sabpole ChildOf(Sabpole mother, Sabpole father, IReadOnlyList<IMutationType> types, Random random)
    {
        Sabpole child = new(MutationSet.Inherit(mother.Mutations, father.Mutations, random));

        OrganId[] organs = [child.Body.Id, .. child.Body.GetOrgans<IOrgan>().Select(organ => organ.Id)];
        foreach (var id in organs)
        {
            foreach (var type in types)
            {
                // Found again each time, since it's a different body after each mutation, and one of them might have removed it.
                if (child.FindOrgan(id) is not { } organ) break;

                if (type.GetMutationFor(new(child, organ, random)) is { } mutation) child = new(child.Mutations.With(mutation));
            }
        }

        return child;
    }

    private IOrgan? FindOrgan(OrganId id) => id == Body.Id ? Body : Body.GetOrgan(id);
}
