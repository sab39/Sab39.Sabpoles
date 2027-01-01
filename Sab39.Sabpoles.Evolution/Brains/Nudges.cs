namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// A little random change to each of a brain's weights, all tried out from the same time. They stay as they are for a while, and then fade away as they're judged by how things feel.
/// </summary>
/// <param name="seed">What they're all picked from, so that they don't have to be saved.</param>
/// <param name="size">Their standard deviation.</param>
/// <param name="plasticities">The <see cref="ConnectionOrgan.Plasticity"/> of what each is for.</param>
internal sealed class Nudges(int seed, float size, float[] plasticities)
{
    /// <summary>
    /// What there is to save about some nudges.
    /// </summary>
    /// <param name="Seed">What they were picked from.</param>
    /// <param name="Size">Their standard deviation.</param>
    /// <param name="Age">How long they've been tried out for, in seconds.</param>
    /// <param name="Left">How much of them hasn't been judged yet, from 1 down to 0.</param>
    /// <param name="Kept">See <see cref="Nudges.Kept"/>.</param>
    internal readonly record struct State(int Seed, float Size, float Age, float Left, float Kept);

    private readonly int seed = seed;
    private readonly float size = size;

    /// <summary>
    /// How much each weight is changed by. None for one that never learns.
    /// </summary>
    public float[] Values { get; } = Pick(new(seed), size, plasticities);

    private static float[] Pick(Random random, float size, float[] plasticities)
    {
        var values = new float[plasticities.Length];
        for (var i = 0; i < values.Length; i++)
        {
            // Picked for every one, whether or not it learns, so that what's picked for the rest doesn't depend on that.
            var value = random.NextGaussian() * size;
            if (plasticities[i] > 0) values[i] = value;
        }

        return values;
    }

    private float age;
    private float left = 1;

    /// <summary>
    /// How much of each of them learning has kept so far, as a fraction, or a negative one if it's gone the other way.
    /// </summary>
    public float Kept { get; private set; }

    /// <summary>
    /// How far learning has pushed each weight by these, squared, on average over whatever they might have been. That's all luck, unless they had something to do with how things felt.
    /// </summary>
    public float Chance => Kept * Kept * this.size * this.size;

    public bool IsDone => this.left <= 0;

    /// <summary>
    /// Passes the time for one step of the brain.
    /// </summary>
    /// <param name="seconds">How long that is.</param>
    /// <param name="rules">How long they stay and take to fade.</param>
    /// <param name="keeping">How much of what fades learning keeps.</param>
    /// <returns>How much of them fades now, as a fraction.</returns>
    public float Fade(float seconds, BrainSettings rules, float keeping)
    {
        this.age += seconds;

        // Give or take rounding.
        if (this.age < rules.NudgeHold + (seconds / 2)) return 0;

        var fading = float.Min(this.left, seconds / rules.NudgeFade);
        this.left -= fading;
        if (this.left < 0.0001f) (fading, this.left) = (fading + this.left, 0);

        Kept += keeping * fading;
        return fading;
    }

    public State GetState() => new(this.seed, this.size, this.age, this.left, Kept);

    /// <summary>
    /// The same nudges as <see cref="GetState"/> was from, for a brain made from the same body.
    /// </summary>
    public static Nudges Restore(State state, float[] plasticities)
        => new(state.Seed, state.Size, plasticities) { age = state.Age, left = state.Left, Kept = state.Kept };
}
