using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// What a sabpole is born as: what it inherited, and the body that makes.
/// </summary>
/// <remarks>
/// It only ever has one body. New mutations happen to that before it's born, and nothing about what it inherited changes after that.
/// </remarks>
public sealed class Phenotype
{
    private readonly BodyBuilder builder;

    /// <summary>
    /// Every gene it inherited that might turn out to be dormant.
    /// </summary>
    private readonly IReadOnlyCollection<InheritedGene> inherited;

    /// <param name="genome">What it is.</param>
    /// <param name="world">The world whose settings say what any gene that's missing from that starts as.</param>
    /// <param name="hueShift">How different its own hue is from what its mutations make it, in degrees either way. It isn't passed on.</param>
    public Phenotype(Genome genome, World world, float hueShift = 0)
        : this(world, genome.Mutations, GetValues(genome), genome.DormantGenes, hueShift, genome.Generation)
    {
    }

    private Phenotype(World world, MutationSet mutations, Func<GeneId, Gene?> getInherited, IReadOnlyCollection<InheritedGene> inherited, float hueShift, int generation)
    {
        Generation = generation;
        this.builder = new(world, getInherited);
        this.inherited = inherited;
        HueShift = hueShift;
        Mutations = mutations;
        Hue = Hues.Normalize(mutations.Hue + hueShift);

        this.builder.Apply(mutations.Mutations);
    }

    private static Func<GeneId, Gene?> GetValues(Genome genome)
    {
        var dormant = genome.DormantGenes.ToDictionary(gene => gene.Id, gene => gene.Gene);
        return id => genome.Genes.TryGetValue(id, out var gene) || dormant.TryGetValue(id, out gene) ? gene : null;
    }

    /// <inheritdoc cref="Genome.Generation"/>
    public int Generation { get; }

    public MutationSet Mutations { get; private set; }

    public SabpoleBody Body => this.builder.Body;

    /// <summary>
    /// How different its own hue is from what its mutations make it, in degrees either way.
    /// </summary>
    public float HueShift { get; }

    /// <summary>
    /// What colour it is, to other sabpoles as well as to us.
    /// </summary>
    public float Hue { get; private set; }

    /// <summary>
    /// What it would take to make it again.
    /// </summary>
    public Genome Genome => new(Mutations, this.builder.Genes, dormantGenes, Generation);

    /// <summary>
    /// The value of every gene in its body.
    /// </summary>
    internal IReadOnlyDictionary<GeneId, Gene> Genes => this.builder.Genes;

    private IEnumerable<InheritedGene> dormantGenes => this.inherited.Where(gene => this.builder.IsDormant(gene.Id, gene.AddedBy));

    /// <summary>
    /// A new child, with mutations and genes inherited from both parents and maybe some new mutations.
    /// </summary>
    /// <remarks>
    /// A gene that both parents have is blended, and one that only one has is as that parent has it. Then each drifts a little as the organ it's for is
    /// made, so those for organs that aren't made stay as they are for whenever they might be needed.
    ///
    /// Each organ the child has from what it inherits gets a chance at each type of mutation, one after another, so each
    /// new mutation sees what those before it did. Organs that are themselves new don't get a chance until the next generation.
    /// </remarks>
    /// <param name="mother">One parent.</param>
    /// <param name="father">The other.</param>
    /// <param name="world">The world it'll live in, for its settings.</param>
    /// <param name="types">Every type of mutation there is. What order they're in matters to repeating a run.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public static Phenotype ChildOf(Phenotype mother, Phenotype father, World world, IReadOnlyList<IMutationType> types, Random random)
    {
        var mutations = SharedOrgans.Keep(MutationSet.Inherit(mother.Mutations, father.Mutations, random), mother, father, random);
        var inherited = InheritGenes(mother, father, mutations, world, random);
        var mutability = float.Lerp(mother.Body.Mutability.Value, father.Body.Mutability.Value, 0.5f);

        Phenotype child = new(
            world,
            mutations,
            id => inherited.TryGetValue(id, out var gene) ? gene.Type.Drift(gene.Gene, gene.OrganType.IsDriftless(gene.Type, gene.Gene) ? 0 : gene.OrganType.GetDriftSize(world, gene.Type), mutability, random) : null,
            inherited.Values,
            Hues.RandomShift(random),
            int.Max(mother.Generation, father.Generation) + 1);

        OrganId[] organs = [child.Body.Id, .. child.Body.GetOrgans<IOrgan>().Select(organ => organ.Id)];
        foreach (var id in organs)
        {
            foreach (var type in types)
            {
                // Looked for again each time, since the last mutation might have removed it, or left it with nothing to do.
                if (child.Body.Find(id) is not { } organ) break;
                if (organ.IsUseless && !type.HappensToUseless) continue;

                if (type.GetMutationFor(new(type, world, child, organ, random)) is { } mutation) child.Add(mutation);
            }
        }

        return child;
    }

    /// <summary>
    /// What a child with these mutations gets for every gene that either parent has, whether or not it turns out to have the organ it's for.
    /// </summary>
    private static OrderedDictionary<GeneId, InheritedGene> InheritGenes(Phenotype mother, Phenotype father, MutationSet mutations, World world, Random random)
    {
        OrderedDictionary<GeneId, InheritedGene> inherited = [];
        foreach (var gene in mother.GetGenesToPassOn(mutations)) inherited.Add(gene.Id, gene);
        foreach (var gene in father.GetGenesToPassOn(mutations))
        {
            inherited[gene.Id] = inherited.TryGetValue(gene.Id, out var fromMother) ? InheritedGene.Blend(fromMother, gene, world.Get<InheritanceSettings>().DimorphismSpread, random) : gene;
        }

        return inherited;
    }

    /// <summary>
    /// What a child with these mutations gets from this parent for each of its genes, dormant ones included. Always in the same order.
    /// </summary>
    private IEnumerable<InheritedGene> GetGenesToPassOn(MutationSet child)
    {
        var shift = Hues.GetOffset(Mutations.Hue, child.Hue);

        var genes = from organ in Body.GetOrgans<IOrgan>().Prepend(Body)
                    from type in organ.Type.Genes
                    let id = new GeneId(organ.Id, type.Name)
                    let gene = organ.GetGeneToPassOn(type, this.builder.Genes[id])
                    select new InheritedGene(id, organ.Type, type, organ.AdaptGeneToHue(type, gene, shift), Body.GetAddedBy(organ.Id));

        return genes.Concat(dormantGenes);
    }

    /// <summary>
    /// Has a new mutation happen to it, which changes its hue as well. Only for before it's born.
    /// </summary>
    /// <remarks>
    /// The mutation comes after every other it has, so applying it to the body as it is comes to the same as making the body again.
    /// </remarks>
    internal void Add(IMutation mutation)
    {
        Mutations = Mutations.With(mutation);
        Hue = Hues.Normalize(Mutations.Hue + HueShift);

        this.builder.AdaptToHue(mutation.HueShift);
        this.builder.Apply([mutation]);
    }
}
