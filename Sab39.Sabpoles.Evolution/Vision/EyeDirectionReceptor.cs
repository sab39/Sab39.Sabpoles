using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// Which way what an eye sees is, on average, going by how strongly its rods and cones respond to each thing between them: see <see cref="Sabpole.GetBearing"/>.
/// </summary>
/// <remarks>
/// Every eye has one. It goes by the way its sabpole is facing rather than the way the eye is.
/// </remarks>
[Organ]
public sealed class EyeDirectionReceptor(OrganContext context) : OrganBase<EyeOrgan>(context), IOrgan<EyeDirectionReceptor>, ISense
{
    public static string Name => "eye direction";

    /// <summary>
    /// The ID that an eye's always has, since it only ever has one.
    /// </summary>
    public static OrganId GetId(OrganId eye) => $"{eye}/direction";

    public static EyeDirectionReceptor AddTo(EyeOrgan eye, BodyBuilder builder) => builder.AddOrgan<EyeDirectionReceptor>(GetId(eye.Id), eye);

    public static EyeDirectionReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => sabpole.GetBearing(Parent.Source);

    private OrganId? unsplit;

    public OrganId Unsplit
    {
        get => this.unsplit ?? Id;
        internal set => this.unsplit = value;
    }
}
