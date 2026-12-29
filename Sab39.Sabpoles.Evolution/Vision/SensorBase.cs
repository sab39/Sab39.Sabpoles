using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What rods and cones have in common.
/// </summary>
public abstract class SensorBase(OrganContext context) : OrganBase<EyeOrgan>(context), IReceptor
{
    /// <summary>
    /// How strong a new one is. It's only its connection that starts weak.
    /// </summary>
    protected const float StartingStrength = 1;

    /// <summary>
    /// How strongly it responds to what it sees.
    /// </summary>
    [Gene(Min = 0.1f, Max = 2, DriftSize = 0.02f)]
    public Gene Strength { get; private init; }

    private OrganId? unsplit;

    public OrganId Unsplit
    {
        get => this.unsplit ?? Id;
        internal set => this.unsplit = value;
    }
}
