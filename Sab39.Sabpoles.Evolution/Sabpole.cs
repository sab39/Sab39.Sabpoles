using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// A placeholder for a sabpole, for trying out how evolution works. In the end it has to be merged somehow with the engine's.
/// </summary>
/// <param name="genome">Everything it inherited.</param>
/// <param name="hueShift">How different its own hue is from what its mutations make it, in degrees either way. It isn't passed on.</param>
public sealed class Sabpole(Genome genome, float hueShift = 0)
{
    public Genome Genome { get; } = genome;

    public MutationSet Mutations => Genome.Mutations;

    public SabpoleBody Body { get; } = genome.CreateBody();

    /// <summary>
    /// How different its own hue is from what its mutations make it, in degrees either way.
    /// </summary>
    public float HueShift { get; } = hueShift;

    /// <summary>
    /// What colour it is, to other sabpoles as well as to us.
    /// </summary>
    public float Hue { get; } = Hues.Normalize(genome.Mutations.Hue + hueShift);

    /// <summary>
    /// A new child, with mutations and genes inherited from both parents and maybe some new mutations.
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
        Sabpole child = new(Genome.Inherit(mother, father, random), Hues.RandomShift(random));

        OrganId[] organs = [child.Body.Id, .. child.Body.GetOrgans<IOrgan>().Select(organ => organ.Id)];
        foreach (var id in organs)
        {
            foreach (var type in types)
            {
                // Found again each time, since it's a different body after each mutation, and one of them might have removed it.
                if (child.Body.Find(id) is not { } organ) break;

                if (type.GetMutationFor(new(type, child, organ, random)) is { } mutation) child = child.With(mutation);
            }
        }

        return child;
    }

    /// <summary>
    /// The same sabpole with one more mutation, and so another hue.
    /// </summary>
    public Sabpole With(IMutation mutation)
    {
        var genes = from organ in Body.GetOrgans<IOrgan>().Prepend(Body)
                    from type in organ.Type.Genes
                    let id = new GeneId(organ.Id, type.Name)
                    select KeyValuePair.Create(id, organ.AdaptGeneToHue(type, Genome.Genes[id], mutation.HueShift));

        return new(new(Mutations.With(mutation), genes.ToDictionary(), Genome.DormantGenes), HueShift);
    }

    /// <summary>
    /// What a child with these mutations gets from this parent for each of its genes, dormant ones included. Always in the same order.
    /// </summary>
    internal IEnumerable<InheritedGene> GetGenesToPassOn(MutationSet child)
    {
        var shift = Hues.GetOffset(Mutations.Hue, child.Hue);

        var genes = from organ in Body.GetOrgans<IOrgan>().Prepend(Body)
                    from type in organ.Type.Genes
                    let id = new GeneId(organ.Id, type.Name)
                    select new InheritedGene(id, type, organ.AdaptGeneToHue(type, organ.GetGeneToPassOn(type, Genome.Genes[id]), shift), Body.GetAddedBy(organ.Id));

        return genes.Concat(Genome.DormantGenes);
    }
}
