using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// How strong a smell is, from 0 to 1.
/// </summary>
[Organ]
public sealed class ScentStrengthReceptor(OrganContext context) : OrganBase<ScentOrganBase>(context), IOrgan<ScentStrengthReceptor>, ISense
{
    public static string Name => "scent strength";

    /// <summary>
    /// The ID that the one in a sense of smell always has.
    /// </summary>
    public static OrganId GetId(OrganId scent) => $"{scent}/strength";

    public static ScentStrengthReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => Parent.Strength;
}
