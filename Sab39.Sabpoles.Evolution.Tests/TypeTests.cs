using Microsoft.Extensions.DependencyInjection;

using Sab39.Core.Entities;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// Types of mutation and organ, and finding all of them there are.
/// </summary>
[TestClass]
public sealed class TypeTests
{
    /// <summary>
    /// Every type of mutation in the real project, in the order they're registered.
    /// </summary>
    public static IReadOnlyList<IMutationType> AllMutationTypes { get; } = GetAll<IMutation, IMutationType>();

    private static IReadOnlyList<TTypeInterface> GetAll<TEntityInterface, TTypeInterface>()
        where TEntityInterface : IEntity<TEntityInterface, TTypeInterface>
        where TTypeInterface : class, IEntityType<TEntityInterface, TTypeInterface>
    {
        ServiceCollection services = new();
        services.AddEntityTypes<TEntityInterface, TTypeInterface>();

        return [.. services.Select(service => (TTypeInterface)service.ImplementationInstance!)];
    }

    [TestMethod]
    public void MutationTypesAreRegistered()
    {
        Assert.Contains(MutationType<GainFinsMutation>.Instance, AllMutationTypes);
        Assert.HasCount(AllMutationTypes.Count, AllMutationTypes.Select(type => type.Identifier).Distinct());
    }

    [TestMethod]
    public void OrganTypesAreRegistered()
    {
        var types = GetAll<IOrgan, IOrganType>();

        Assert.Contains(OrganType<FinsOrgan>.Instance, types);
        Assert.HasCount(types.Count, types.Select(type => type.Identifier).Distinct());
    }

    [TestMethod]
    public void IdentifiersLeaveOutTheFamilysName()
    {
        Assert.AreEqual("GainFins", MutationType<GainFinsMutation>.Instance.Identifier);
        Assert.AreEqual("Fins", OrganType<FinsOrgan>.Instance.Identifier);
        Assert.AreEqual("SpeedReceptor", OrganType<SpeedReceptor>.Instance.Identifier);
    }

    /// <summary>
    /// A mutation with a class of its own for its type, which makes it likelier than it says.
    /// </summary>
    [Mutation<CustomMutationType>]
    private sealed class CustomMutation(MutationContext<TestOrgan> context) : MutationBase<TestOrgan>(context), IMutation<CustomMutation>
    {
        public static string Name => "custom";

        public static float Likelihood => 0;

        public static CustomMutation? Create(MutationContext context) => new(context.For<TestOrgan>());

        public override void ApplyTo(TestOrgan organ, BodyBuilder builder) { }
    }

    private sealed class CustomMutationType : MutationType<CustomMutation>
    {
        public override float Likelihood => 0.25f;
    }

    [Organ<CustomOrganType>]
    private sealed class CustomOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<CustomOrgan>
    {
        public static string Name => "custom";

        public static CustomOrgan Create(OrganContext context) => new(context);
    }

    private sealed class CustomOrganType : OrganType<CustomOrgan>;

    [TestMethod]
    public void AttributesCanAskForACustomType()
    {
        Assert.IsInstanceOfType<CustomMutationType>(MutationType<CustomMutation>.Instance);
        Assert.IsInstanceOfType<CustomOrganType>(OrganType<CustomOrgan>.Instance);
    }

    private static readonly Sabpole sabpole = new(new(new([TestMutation.Adding("mutation", "organ")])));

    private static IMutation? GetCustomMutation(IOrgan organ, Random random)
    {
        var type = MutationType<CustomMutation>.Instance;
        return type.GetMutationFor(new(type, sabpole, organ, random));
    }

    [TestMethod]
    [DataRow(0f, true)]
    [DataRow(0.24f, true)]
    [DataRow(0.25f, false)]
    [DataRow(0.99f, false)]
    public void MutationsHappenAsOftenAsTheyAreLikely(float roll, bool happens)
        => Assert.AreEqual(happens, GetCustomMutation(sabpole.Body.GetOrgan("organ")!, new FixedRandom(roll)) is not null);

    [TestMethod]
    public void MutationsOnlyHappenToOrgansTheyApplyTo()
        => Assert.IsNull(GetCustomMutation(sabpole.Body, new FixedRandom(0)));

    [TestMethod]
    public void NewMutationKnowsItsTypeAndOrgan()
    {
        var mutation = GetCustomMutation(sabpole.Body.GetOrgan("organ")!, new FixedRandom(0)) as CustomMutation;

        Assert.IsNotNull(mutation);
        Assert.AreSame(MutationType<CustomMutation>.Instance, mutation.Type);
        Assert.AreEqual<OrganId>("organ", mutation.OrganId);
        Assert.AreEqual(1, mutation.Sequence);
    }

    [TestMethod]
    public void NewMutationsHaveTheirOwnIdsAndHueShiftsButCanBeRepeated()
    {
        var organ = (TestOrgan)sabpole.Body.GetOrgan("organ")!;
        var type = MutationType<CustomMutation>.Instance;
        Random random = new(1);

        CustomMutation first = new(new(type, sabpole, organ, random));
        CustomMutation second = new(new(type, sabpole, organ, random));
        CustomMutation repeated = new(new(type, sabpole, organ, new Random(1)));

        Assert.AreNotEqual(first.Id, second.Id);
        Assert.AreNotEqual(first.HueShift, second.HueShift);
        Assert.AreEqual(first.Id, repeated.Id);
        Assert.AreEqual(first.HueShift, repeated.HueShift);
    }
}
