using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Which way a smell is coming from: see <see cref="Sabpole.GetBearing"/>.
/// </summary>
[Organ]
public sealed class ScentDirectionReceptor(OrganContext context) : OrganBase<ScentOrganBase>(context), IOrgan<ScentDirectionReceptor>, ISense
{
    public static string Name => "scent direction";

    /// <summary>
    /// The ID that the one in a sense of smell always has.
    /// </summary>
    public static OrganId GetId(OrganId scent) => $"{scent}/direction";

    public static ScentDirectionReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => sabpole.GetBearing(Parent.Source);
}
