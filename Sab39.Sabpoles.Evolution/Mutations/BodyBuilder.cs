using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Makes a body by applying mutations to it, and is what each of them changes it with.
/// </summary>
/// <remarks>
/// There's one of these for each body, and every mutation is only applied to it once. New ones are applied to it as it is.
///
/// They're applied in the order they're given, which is the order they're in a <see cref="MutationSet"/>. One whose organ isn't there waits until it is, and is then the next
/// to be applied, unless another before it is waiting for the same thing. If its organ never turns up, it's dormant.
/// </remarks>
public sealed class BodyBuilder
{
    /// <summary>
    /// Finds what was inherited for a gene, or null if nothing was. It's only asked once for each.
    /// </summary>
    private readonly Func<GeneId, Gene?> getInherited;

    /// <summary>
    /// What it's said so far. An organ that's removed might be added again, and then has the same.
    /// </summary>
    private readonly Dictionary<GeneId, Gene?> inherited = [];

    /// <summary>
    /// The value of every gene in the body.
    /// </summary>
    private readonly Dictionary<GeneId, Gene> genes = [];

    /// <summary>
    /// Which mutations added each organ in the body, not counting any that have been undone. None for those that are built in.
    /// </summary>
    private readonly Dictionary<OrganId, List<MutationId>> addedBy = [];

    private readonly HashSet<OrganId> removed = [];

    /// <param name="world">The world whose settings say what new things are like.</param>
    /// <param name="getInherited">
    /// Finds what was inherited for a gene, just before the organ it's for is made, or null for it to start as whatever adds the organ says.
    /// </param>
    internal BodyBuilder(World world, Func<GeneId, Gene?> getInherited)
    {
        World = world;
        this.getInherited = getInherited;

        AddGenes(SabpoleBodyOrganType.Instance, SabpoleBody.UniqueId, [.. SabpoleBody.StartingGenes.Select(gene => (gene.Key, gene.Value))]);
        Body = SabpoleBodyOrganType.Instance.CreateBody(this.genes);
        Body.SetAddedBy(this.addedBy);

        foreach (var (type, id) in SabpoleBody.BuiltIn)
        {
            Body.Add(type.CreateOrgan(id, Body, this.genes), Body);
            this.addedBy.Add(id, []);
        }
    }

    /// <summary>
    /// The world whose settings say what new things are like. Only for what genes start as, since anything else has to be the same wherever a mutation
    /// ends up.
    /// </summary>
    public World World { get; }

    /// <summary>
    /// The body as it is so far.
    /// </summary>
    public SabpoleBody Body { get; }

    /// <inheritdoc cref="genes"/>
    internal IReadOnlyDictionary<GeneId, Gene> Genes => this.genes;

    /// <summary>
    /// Whether a gene is for an organ that's only missing because a mutation that adds it is waiting for something, rather than removed.
    /// </summary>
    /// <param name="gene">Which gene.</param>
    /// <param name="addedBy">The mutations that add the organ.</param>
    internal bool IsDormant(GeneId gene, IReadOnlyCollection<MutationId> addedBy)
        => !this.genes.ContainsKey(gene) && !this.removed.Contains(gene.Organ) && this.waiting.Any(step => addedBy.Contains(step.Mutation));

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

    /// <summary>
    /// How many mutations there have been so far.
    /// </summary>
    private int count;

    private MutationId currentMutation => this.current?.Mutation ?? throw new InvalidOperationException("A body can only be changed by a mutation that's being applied to it.");

    private bool IsReady(IReadOnlyList<OrganId> needs) => needs.All(id => Body.Find(id) is not null);

    /// <summary>
    /// Applies some more mutations, and any that were waiting for what those do. They have to come after all those there have been already.
    /// </summary>
    internal void Apply(IEnumerable<IMutation> mutations)
    {
        foreach (var mutation in mutations)
        {
            this.waiting.Add(new(this.count++, mutation.Id, [mutation.OrganId], () => mutation.ApplyTo(Body.Find(mutation.OrganId)!, this)));
        }

        while (this.waiting.FirstOrDefault(step => IsReady(step.Needs)) is { } next)
        {
            this.waiting.Remove(next);
            this.current = next;
            next.Run();
        }

        this.current = null;
        NeuronBase.MarkUseless(Body);
    }

    /// <summary>
    /// Changes whichever genes go by the sabpole's hue, for when that changes.
    /// </summary>
    /// <param name="shift">How much it's changed by, in degrees either way.</param>
    internal void AdaptToHue(float shift)
    {
        foreach (var organ in Body.GetOrgans<IOrgan>())
        {
            var isChanged = false;
            foreach (var type in organ.Type.Genes)
            {
                GeneId id = new(organ.Id, type.Name);
                var adapted = organ.AdaptGeneToHue(type, this.genes[id], shift);

                isChanged |= adapted != this.genes[id];
                this.genes[id] = adapted;
            }

            if (isChanged) organ.Type.SetGenes(organ, this.genes);
        }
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

        AddGenes(type, id, startingGenes);

        var organ = type.CreateOrgan(id, parent, this.genes);
        Body.Add(organ, parent);
        this.addedBy.Add(id, [this.currentMutation]);
        this.removed.Remove(id);

        return organ;
    }

    /// <summary>
    /// Finds a value for every gene of an organ that's about to be made: what was inherited, or otherwise what it starts as.
    /// </summary>
    private void AddGenes(IOrganType type, OrganId organ, IReadOnlyList<(string Name, Gene Gene)> startingGenes)
    {
        foreach (var (name, gene) in startingGenes)
        {
            var geneType = type.Genes.FirstOrDefault(known => known.Name == name)
                ?? throw new ArgumentException($"{type.Identifier} has no gene called {name}.", nameof(startingGenes));

            this.genes[new(organ, name)] = gene with { Value = geneType.Normalize(gene.Value) };
        }

        foreach (var id in type.Genes.Select(gene => new GeneId(organ, gene.Name)))
        {
            if (!this.inherited.TryGetValue(id, out var value)) this.inherited.Add(id, value = this.getInherited(id));
            if (value is { } gene) this.genes[id] = gene;
        }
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

            foreach (var type in each.Type.Genes) this.genes.Remove(new(each.Id, type.Name));
        }

        Body.Remove(organ);

        var ids = gone.Select(each => each.Id).ToHashSet();
        foreach (var dependent in Body.GetOrgans<IOrgan>().Where(other => other.Needs.Any(ids.Contains)).ToList()) Remove(dependent);
    }
}
