namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Values that are fixed for now but might become genes later.
/// </summary>
/// <remarks>
/// Its only job is to hold those values, so turning one into a gene starts with finding it here.
/// The planning doc's "Fixed now, maybe a gene later" list is the same list.
/// </remarks>
public static class FixedForNow
{
    /// <summary>
    /// How long after trying to mate a sabpole has to wait before it can try again, in seconds.
    /// </summary>
    public const float MatingCooldown = 5;
}
