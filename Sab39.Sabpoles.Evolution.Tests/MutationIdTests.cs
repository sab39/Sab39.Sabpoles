using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class MutationIdTests
{
    [TestMethod]
    public void NewIdsAreEightLetters()
        => Assert.MatchesRegex("^[a-z]{8}$", MutationId.Create(new Random(1)).Value);

    [TestMethod]
    public void NewIdsDifferButCanBeRepeated()
    {
        var ids = createMany();

        Assert.HasCount(ids.Length, ids.Distinct());
        CollectionAssert.AreEqual(ids, createMany());

        static MutationId[] createMany()
        {
            Random random = new(1);
            return [.. Enumerable.Range(0, 1000).Select(_ => MutationId.Create(random))];
        }
    }

    [TestMethod]
    public void OrganIdsComeFromTheMutations()
    {
        MutationId id = "abc";

        Assert.AreEqual(new OrganId("abc"), id.GetOrganId());
        Assert.AreEqual(new OrganId("abc/2"), id.GetOrganId(2));
        Assert.AreEqual(new OrganId("abc/left"), id.GetOrganId("left"));
    }
}
