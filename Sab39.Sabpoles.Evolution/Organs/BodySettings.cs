using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What it takes to be alive, to grow and to hold energy, and how that wears a sabpole out.
/// </summary>
[Settings]
public sealed class BodySettings
{
    /// <summary>
    /// How much energy a sabpole can hold per unit of body area.
    /// </summary>
    [Rule("Energy and aging", Min = 0.001f)]
    public float EnergyPerArea { get; set; } = 1.8f;

    /// <summary>
    /// How much more mass a sabpole that can hold twice as much energy for its size has, as a fraction. Mass makes it harder to get
    /// moving, stop and turn, and to push around.
    /// </summary>
    [Rule("Energy and aging", Max = 1)]
    public float StorageMass { get; set; } = 0.5f;

    /// <summary>
    /// How much energy only being alive costs, doing nothing, per unit of body area per second.
    /// </summary>
    /// <remarks>
    /// Almost nothing: a full sabpole that did nothing at all would last over an hour.
    /// </remarks>
    [Rule("Energy and aging")]
    public float RestingCostPerArea { get; set; } = 0.001f;

    /// <summary>
    /// How much energy growing costs, per unit of body area gained. Charged to the mother for a
    /// fetus.
    /// </summary>
    [Rule("Energy and aging")]
    public float GrowthCostPerArea { get; set; } = 0.01f;

    /// <summary>
    /// How much energy a sabpole has to spend, as a multiple of how much it could hold at the time, for aging to
    /// multiply every cost by e and divide every effect by it.
    /// </summary>
    /// <remarks>
    /// Exponential, so it's barely noticeable for a while and then gets steep. The energy in what's in its stomach at the time counts as being able to hold that much more.
    /// </remarks>
    [Rule("Energy and aging", Min = 0.001f)]
    public float AgingExertion { get; set; } = 0.89f;

    /// <summary>
    /// How much a sabpole ages in an hour just by being alive, however little energy it spends, on top of
    /// what spending it does. At 1, every hour multiplies every cost by e and divides every effect by it. At
    /// 0, only spending energy ages it.
    /// </summary>
    /// <remarks>
    /// So that one that hardly exerts itself still grows old.
    /// </remarks>
    [Rule("Energy and aging")]
    public float AgingPerHour { get; set; } = 1.6f;
}
