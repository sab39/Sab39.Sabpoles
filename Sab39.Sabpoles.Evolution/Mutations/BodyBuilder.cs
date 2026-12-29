using Sab39.Sabpoles.Evolution.Brain;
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
    /// Which mutations added each organ in the body, not counting any that have been undone. None for those that are built in.
    /// </summary>
    private readonly Dictionary<OrganId, List<MutationId>> addedBy = [];

    private readonly HashSet<OrganId> removed = [];

    /// <param name="mutations">The mutations to apply.</param>
    /// <param name="genes">Values for genes. Any that are missing start as whatever adds the organ says.</param>
    internal BodyBuilder(MutationSet mutations, IReadOnlyDictionary<GeneId, Gene> genes)
    {
        this.given = genes;
        this.genes = genes.ToDictionary();
        foreach (var (name, gene) in SabpoleBody.StartingGenes) this.genes.TryAdd(new(SabpoleBody.UniqueId, name), gene);

        Body = SabpoleBodyOrganType.Instance.CreateBody(this.genes);
        foreach (var (type, id) in SabpoleBody.BuiltIn)
        {
            Body.Add(type.CreateOrgan(id, Body, this.genes), Body);
            this.addedBy.Add(id, []);
        }

        Dormant = Apply(mutations);
        foreach (var useless in NeuronBase.FindUseless(Body)) Remove(useless);

        Body.SetAddedBy(this.addedBy);
    }

    /// <summary>
    /// The body as it is so far.
    /// </summary>
    public SabpoleBody Body { get; }

    /// <summary>
    /// The mutations that had nothing to apply to, or that are still waiting to do some of what they do.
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
    /// Whether an organ was there at some point, but isn't any more.
    /// </summary>
    internal bool IsRemoved(OrganId organ) => this.removed.Contains(organ);

    /// <summary>
    /// Something for a mutation to do, once there's everything it needs.
    /// </summary>
    /// <param name="Order">Where the mutation comes in the order they're applied in.</param>
    /// <param name="Mutation">The mutation.</param>
    /// <param name="Needs">The organs that have to be there.</param>
    /// <param name="Run">What to do.</param>
    private sealed record Step(int Order, MutationId Mutation, IReadOnlyList<OrganId> Needs, Action Run);

    /// <summary>
    /// Everything still to do, in order.
    /// </summary>
    private readonly List<Step> waiting = [];

    private Step? current;

    private MutationId currentMutation => this.current?.Mutation ?? throw new InvalidOperationException("A body can only be changed by a mutation that's being applied to it.");

    private bool IsReady(IReadOnlyList<OrganId> needs) => needs.All(id => Body.Find(id) is not null);

    /// <summary>
    /// Applies every mutation that it can, and returns the rest.
    /// </summary>
    private HashSet<MutationId> Apply(MutationSet mutations)
    {
        this.waiting.AddRange(mutations.Mutations.Select((mutation, index)
            => new Step(index, mutation.Id, [mutation.OrganId], () => mutation.ApplyTo(Body.Find(mutation.OrganId)!, this))));

        while (this.waiting.FirstOrDefault(step => IsReady(step.Needs)) is { } next)
        {
            this.waiting.Remove(next);
            this.current = next;
            next.Run();
        }

        this.current = null;
        return this.waiting.Select(step => step.Mutation).ToHashSet();
    }

    /// <summary>
    /// Does something once some organs are all there: straight away if they are already, and never if they never are.
    /// </summary>
    /// <param name="organs">The IDs of the organs it needs.</param>
    /// <param name="action">What to do.</param>
    public void When(IReadOnlyList<OrganId> organs, Action action)
    {
        if (IsReady(organs))
        {
            action();
            return;
        }

        Step step = new(this.current?.Order ?? 0, this.currentMutation, organs, action);
        var after = this.waiting.FindIndex(other => other.Order > step.Order);
        this.waiting.Insert(after < 0 ? this.waiting.Count : after, step);
    }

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
        => (TOrgan)Add(OrganType<TOrgan>.Instance, id, parent, startingGenes);

    /// <summary>
    /// Adds another organ just like one that's there, but without anything that's part of it. In every other way it's like
    /// <see cref="AddOrgan"/>, so its genes only start the same.
    /// </summary>
    /// <param name="original">The organ to copy.</param>
    /// <param name="id">The new organ's ID.</param>
    /// <param name="parent">The organ the new one is part of.</param>
    /// <param name="scale">What to multiply what one of its genes starts as by, if any.</param>
    public TOrgan AddCopy<TOrgan>(TOrgan original, OrganId id, IOrgan parent, (string Name, float Factor)? scale = null)
        where TOrgan : class, IOrgan
        => (TOrgan)Add(original.Type, id, parent, [.. original.Type.Genes.Select(type =>
        {
            var gene = this.genes[new(original.Id, type.Name)];
            return (type.Name, type.Name == scale?.Name ? gene with { Value = gene.Value * scale.Value.Factor } : gene);
        })]);

    private IOrgan Add(IOrganType type, OrganId id, IOrgan parent, IReadOnlyList<(string Name, Gene Gene)> startingGenes)
    {
        if (Body.Find(id) is { } existing)
        {
            if (existing.Type != type || existing.Parent != parent)
            {
                throw new InvalidOperationException(
                    $"{this.currentMutation} can't add {id} to {parent.Id} as a {type.Identifier}, since there's already a {existing.Type.Identifier} with that ID in {existing.Parent?.Id.Value ?? "nothing"}.");
            }

            this.addedBy[id].Add(this.currentMutation);
            return existing;
        }

        foreach (var (name, gene) in startingGenes)
        {
            var geneType = type.Genes.FirstOrDefault(known => known.Name == name)
                ?? throw new ArgumentException($"{type.Identifier} has no gene called {name}.", nameof(startingGenes));

            this.genes.TryAdd(new(id, name), gene with { Value = geneType.Normalize(gene.Value) });
        }

        var organ = type.CreateOrgan(id, parent, this.genes);
        Body.Add(organ, parent);
        this.addedBy.Add(id, [this.currentMutation]);
        this.removed.Remove(id);

        return organ;
    }

    /// <summary>
    /// Which mutations have added an organ so far, not counting any that have been undone.
    /// </summary>
    public IReadOnlyCollection<MutationId> GetAddedBy(OrganId organ) => this.addedBy.TryGetValue(organ, out var mutations) ? [.. mutations] : [];

    /// <summary>
    /// Undoes what some mutations did to add an organ. If that's all that added it, it's removed, along with everything that's part of it or that
    /// needs it.
    /// </summary>
    /// <param name="organ">The organ.</param>
    /// <param name="undone">The mutations that added it, as far as the one removing it knows: see <see cref="SabpoleBody.GetAddedBy"/>.</param>
    public void RemoveOrgan(IOrgan organ, IReadOnlyCollection<MutationId> undone)
    {
        if (organ.Parent is null) throw new ArgumentException("The body itself can't be removed.", nameof(organ));

        var adders = this.addedBy[organ.Id];
        if (adders.Count == 0) throw new ArgumentException($"{organ.Id} is built in, so it can't be removed.", nameof(organ));

        adders.RemoveAll(undone.Contains);
        if (adders.Count == 0) Remove(organ);
    }

    /// <summary>
    /// The same, for an organ that might have gone already.
    /// </summary>
    public void RemoveOrgan(OrganId id, IReadOnlyCollection<MutationId> undone)
    {
        if (Body.Find(id) is { } organ) RemoveOrgan(organ, undone);
    }

    private void Remove(IOrgan organ)
    {
        List<IOrgan> gone = [organ, .. organ.GetOrgans<IOrgan>()];
        foreach (var each in gone)
        {
            this.addedBy.Remove(each.Id);
            this.removed.Add(each.Id);

            // If it's added again, it starts as whatever adds it then says.
            foreach (var id in each.Type.Genes.Select(type => new GeneId(each.Id, type.Name)))
            {
                if (!this.given.ContainsKey(id)) this.genes.Remove(id);
            }
        }

        Body.Remove(organ);

        var ids = gone.Select(each => each.Id).ToHashSet();
        foreach (var dependent in Body.GetOrgans<IOrgan>().Where(other => other.Needs.Any(ids.Contains)).ToList()) Remove(dependent);
    }
}
