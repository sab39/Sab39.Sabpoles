using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// Which of a sabpole's genes one is: the same in every sabpole that has the same organ.
/// </summary>
/// <param name="Organ">The organ it belongs to.</param>
/// <param name="Name">The name of the organ's property for it.</param>
public readonly record struct GeneId(OrganId Organ, string Name)
{
    public override string ToString() => $"{Organ}.{Name}";
}
