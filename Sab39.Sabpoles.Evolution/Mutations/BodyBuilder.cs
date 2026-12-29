using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Makes a body by applying mutations to it, and is what each of them changes it with.
/// </summary>
/// <remarks>
/// They're applied in the order they're in a <see cref="MutationSet"/>. One whose organ isn't there waits until it is, and is then the next
/// to be applied, unless another before it is waiting for the same thing. If its organ never turns up, it's dormant.
/// </remarks>
public sealed class BodyBuilder
{
    /// <summary>
    /// The values there were to begin with, whether or not there's an organ for them.
    /// </summary>
    private readonly IReadOnlyDictionary<GeneId, Gene> given;

    /// <summary>
    /// Those, and what everything else in the body has started as.
    /// </summary>
    private readonly Dictionary<GeneId, Gene> genes;

    /// <summary>
    /// Which mutations added each organ in the body, not counting any that have been undone.
    /// </summary>
    private readonly Dictionary<OrganId, List<MutationId>> addedBy = [];

    /// <summary>
    /// The mutation that's being applied.
    /// </summary>
    private MutationId current;

    /// <param name="mutations">The mutations to apply.</param>
    /// <param name="genes">Values for genes. Any that are missing start as whatever adds the organ says.</param>
    internal BodyBuilder(MutationSet mutations, IReadOnlyDictionary<GeneId, Gene> genes)
    {
        this.given = genes;
        this.genes = genes.ToDictionary();
        foreach (var (name, gene) in SabpoleBody.StartingGenes) this.genes.TryAdd(new(SabpoleBody.UniqueId, name), gene);

        Body = SabpoleBodyOrganType.Instance.CreateBody(this.genes);
        Dormant = Apply(mutations);
        Body.SetAddedBy(this.addedBy);
    }

    /// <summary>
    /// Applies every mutation that it can, and returns the rest.
    /// </summary>
    private HashSet<MutationId> Apply(MutationSet mutations)
    {
        List<IMutation> waiting = [.. mutations.Mutations];
        while (waiting.FirstOrDefault(mutation => Body.Find(mutation.OrganId) is not null) is { } next)
        {
            waiting.Remove(next);
            this.current = next.Id;
            next.ApplyTo(Body.Find(next.OrganId)!, this);
        }

        return waiting.Select(mutation => mutation.Id).ToHashSet();
    }

    internal SabpoleBody Body { get; }

    /// <summary>
    /// The mutations that had nothing to apply to.
    /// </summary>
    internal IReadOnlySet<MutationId> Dormant { get; }

    /// <summary>
    /// The value of every gene in the body.
    /// </summary>
    internal IEnumerable<KeyValuePair<GeneId, Gene>> Genes
        => from organ in Body.GetOrgans<IOrgan>().Prepend(Body)
           from type in organ.Type.Genes
           let id = new GeneId(organ.Id, type.Name)
           select KeyValuePair.Create(id, this.genes[id]);

    /// <summary>
    /// Adds an organ. If another mutation has already added the same one in the same place, it's that one, and both have to be undone to remove it.
    /// </summary>
    /// <param name="id">The new organ's ID.</param>
    /// <param name="parent">The organ it's part of.</param>
    /// <param name="startingGenes">
    /// What its genes start as, by name. After that they're inherited, and drift, so this only counts for a sabpole that hasn't inherited any.
    /// </param>
    /// <exception cref="InvalidOperationException">There's already an organ with that ID that's part of something else, or of another type.</exception>
    public TOrgan AddOrgan<TOrgan>(OrganId id, IOrgan parent, params IReadOnlyList<(string Name, Gene Gene)> startingGenes)
        where TOrgan : class, IOrgan<TOrgan>
    {
        if (Body.Find(id) is { } existing)
        {
            if (existing is not TOrgan same || existing.Parent != parent)
            {
                throw new InvalidOperationException(
                    $"{this.current} can't add {id} to {parent.Id} as a {typeof(TOrgan)}, since there's already a {existing.GetType()} with that ID in {existing.Parent?.Id.Value ?? "nothing"}.");
            }

            this.addedBy[id].Add(this.current);
            return same;
        }

        var type = OrganType<TOrgan>.Instance;
        foreach (var (name, gene) in startingGenes)
        {
            if (type.Genes.All(known => known.Name != name)) throw new ArgumentException($"{type.Identifier} has no gene called {name}.", nameof(startingGenes));

            this.genes.TryAdd(new(id, name), gene);
        }

        var organ = (TOrgan)type.CreateOrgan(id, parent, this.genes);
        parent.AddChild(organ);
        this.addedBy.Add(id, [this.current]);

        return organ;
    }

    /// <summary>
    /// Undoes what some mutations did to add an organ. If that's all that added it, it's removed, along with everything that's part of it.
    /// </summary>
    /// <param name="organ">The organ.</param>
    /// <param name="undone">The mutations that added it, as far as the one removing it knows: see <see cref="SabpoleBody.GetAddedBy"/>.</param>
    public void RemoveOrgan(IOrgan organ, IReadOnlyCollection<MutationId> undone)
    {
        if (organ.Parent is not { } parent) throw new ArgumentException("The body itself can't be removed.", nameof(organ));

        var adders = this.addedBy[organ.Id];
        adders.RemoveAll(undone.Contains);
        if (adders.Count > 0) return;

        foreach (var gone in organ.GetOrgans<IOrgan>().Prepend(organ))
        {
            this.addedBy.Remove(gone.Id);

            // If it's added again, it starts as whatever adds it then says.
            foreach (var id in gone.Type.Genes.Select(type => new GeneId(gone.Id, type.Name)))
            {
                if (!this.given.ContainsKey(id)) this.genes.Remove(id);
            }
        }

        parent.RemoveChild(organ);
    }
}
