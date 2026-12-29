using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// An organ that does nothing, and can be part of any other.
/// </summary>
[Organ]
public sealed class TestOrgan(OrganContext context) : OrganBase<IOrgan>(context), IOrgan<TestOrgan>
{
    public static string Name => "test organ";

    public static TestOrgan Create(OrganContext context) => new(context);

    public static OrganAddition Add(OrganId id) => OrganAddition.Of<TestOrgan>(id);

    public static OrganAddition Add(OrganId id, OrganId parent) => OrganAddition.Of<TestOrgan>(id, parent);
}
