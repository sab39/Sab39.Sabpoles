using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Vision;

/// <summary>
/// What rods and cones have in common.
/// </summary>
public abstract class SensorBase(OrganContext context) : OrganBase<EyeOrgan>(context), ISense
{
    /// <summary>
    /// How strongly it responds to what it sees.
    /// </summary>
    [Gene(Min = 0.1f, Max = 2, DriftSize = 0.02f)]
    public Gene Strength { get; private init; }

    /// <summary>
    /// How much it saw the last time its sabpole looked: see <see cref="EyeOrganType"/>.
    /// </summary>
    public float Seen { get; internal set; }

    public float Read(Sabpole sabpole) => Seen;

    /// <summary>
    /// How strongly it responds to something in view.
    /// </summary>
    /// <param name="seen">How big it looks and how central it is, together, from 0 to 1.</param>
    /// <param name="thing">What it is.</param>
    public abstract float GetResponse(float seen, IThing thing);

    private OrganId? unsplit;

    public OrganId Unsplit
    {
        get => this.unsplit ?? Id;
        internal set => this.unsplit = value;
    }
}
