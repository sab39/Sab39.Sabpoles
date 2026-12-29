namespace Sab39.Sabpoles.Evolution;

public static class RandomExtensions
{
    extension(Random random)
    {
        /// <summary>
        /// A random number from a normal distribution with a mean of 0 and a standard deviation of 1.
        /// </summary>
        /// <remarks>
        /// By the Box-Muller transform, which takes two random numbers.
        /// </remarks>
        public float NextGaussian()
            => float.Sqrt(-2 * float.Log(1 - random.NextSingle())) * float.Cos(float.Tau * random.NextSingle());
    }
}
