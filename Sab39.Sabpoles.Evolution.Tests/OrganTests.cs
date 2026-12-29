using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class OrganTests
{
    /// <summary>
    /// A body with two organs in it, <c>a</c> and <c>b</c>, and in <c>a</c>, <c>a1</c> with <c>a2</c> inside it. There are fins as well, in the body.
    /// </summary>
    private readonly SabpoleBody body = new MutationSet(
    [
        new TestMutation("mutation")
        {
            Additions =
            [
                TestOrgan.Add("a"),
                TestOrgan.Add("a1", "a"),
                TestOrgan.Add("a2", "a1"),
                TestOrgan.Add("b"),
                OrganAddition.Of<FinsOrgan>(FinsOrgan.UniqueId),
            ],
        },
    ]).CreateBody();

    [TestMethod]
    public void GetOrganFindsOneByIdHoweverDeep()
    {
        Assert.AreEqual<OrganId?>("a2", this.body.GetOrgan("a2")?.Id);
        Assert.IsNull(this.body.GetOrgan("missing"));
    }

    [TestMethod]
    public void GetOrganLooksOnlyInsideTheOrganItself()
    {
        var a = this.body.GetOrgan("a")!;

        Assert.IsNotNull(a.GetOrgan("a2"));
        Assert.IsNull(a.GetOrgan("a"));
        Assert.IsNull(a.GetOrgan("b"));
    }

    [TestMethod]
    public void GetOrgansListsEachBeforeThoseThatArePartOfIt()
        => CollectionAssert.AreEqual(new OrganId[] { "a", "a1", "a2", "b" }, this.body.GetOrgans<TestOrgan>().Select(organ => organ.Id).ToArray());

    [TestMethod]
    public void GetOrganByTypeFindsTheOnlyOne()
    {
        Assert.AreEqual(FinsOrgan.UniqueId, this.body.GetOrgan<FinsOrgan>()?.Id);
        Assert.IsNull(this.body.GetOrgan<TailOrgan>());
        Assert.ThrowsExactly<InvalidOperationException>(() => this.body.GetOrgan<TestOrgan>());
    }

    [TestMethod]
    public void GetParentsGoesUpToTheBody()
    {
        var a2 = this.body.GetOrgan("a2")!;

        CollectionAssert.AreEqual(new OrganId[] { "a1", "a", SabpoleBody.UniqueId }, a2.GetParents().Select(organ => organ.Id).ToArray());
        Assert.AreSame(this.body, a2.GetBody());
        Assert.IsEmpty(this.body.GetParents());
    }

    [TestMethod]
    public void OrganHasToBePartOfTheRightKindOfOrgan()
    {
        var type = OrganType<FinsOrgan>.Instance;

        Assert.ThrowsExactly<ArgumentException>(() => type.CreateOrgan("fins", null));
        Assert.ThrowsExactly<ArgumentException>(() => type.CreateOrgan("fins", this.body.GetOrgan("a")));
    }

    [TestMethod]
    public void CreatedOrganIsNotAChildUntilItIsAdded()
    {
        SabpoleBody parent = new();
        var organ = OrganType<FinsOrgan>.Instance.CreateOrgan("fins", parent);

        Assert.IsInstanceOfType<FinsOrgan>(organ);
        Assert.AreSame(OrganType<FinsOrgan>.Instance, organ.Type);
        Assert.AreSame(parent, organ.Parent);
        Assert.IsEmpty(parent.Children);
    }
}
