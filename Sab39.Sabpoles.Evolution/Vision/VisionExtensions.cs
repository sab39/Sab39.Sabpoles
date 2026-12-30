using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Vision;

public static class VisionExtensions
{
    extension(VisionSettings settings)
    {
        /// <summary>
        /// What one of the genes of a new eye, or of its rods or a cone, starts as.
        /// </summary>
        /// <param name="name">Which gene.</param>
        /// <param name="getValue">Its value, from the settings if there's one for it.</param>
        public (string Name, Gene Gene) GetStartingGene(string name, Func<VisionSettings, float> getValue) => (name, new(getValue(settings), settings.NewDimorphism));
    }
}
