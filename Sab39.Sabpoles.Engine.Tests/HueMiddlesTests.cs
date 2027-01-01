namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class HueMiddlesTests
{
    private static Tally At(params (int Hue, int Count)[] hues) => Tally.Of([.. hues.SelectMany(each => Enumerable.Repeat(each.Hue / Spread.HueStep, each.Count))]);

    private static IReadOnlyList<int> Find(int minutes, Func<int, Tally> at) => HueMiddles.Find([.. Enumerable.Range(0, minutes).Select(minute => (minute * 60f, at(minute)))], 270);

    [TestMethod]
    public void StaysWhereTheyStartUntilTheyMove()
    {
        var middles = Find(60, _ => At((260, 10), (270, 10)));
        Assert.IsTrue(middles.All(middle => middle == 27));
        Assert.IsTrue(Find(60, _ => At()).All(middle => middle == 27));
    }

    [TestMethod]
    public void FollowsThemRoundTheCircleAStepAtATime()
    {
        // Down from 270, past 0, and on round to 300.
        var middles = Find(600, minute => At((((270 - (minute / 2)) % 360 + 360) % 360, 100)));
        foreach (var (before, after) in middles.Zip(middles.Skip(1))) Assert.IsTrue(after == before || after == (before + 35) % 36, $"{before} to {after}");

        for (var minute = 30; minute < 570; minute++)
        {
            var hue = (270 - (minute / 2) + 360) % 360;
            Assert.IsLessThan(20, float.Abs(Evolution.Hues.GetOffset(hue, middles[minute] * 10)), $"at {minute} minutes");
        }
    }

    [TestMethod]
    public void PutsTheGapAtTheEnds()
    {
        // Either side of 0, and nothing anywhere near 180.
        var middle = Find(200, _ => At((300, 30), (350, 80), (20, 100), (60, 40)))[^1];
        Assert.IsLessThan(20, float.Abs(Evolution.Hues.GetOffset(0, middle * 10)));
    }

    [TestMethod]
    public void HardlyMovesForAMomentWhenTheyAreAllTheWayRound()
    {
        var middles = Find(200, minute => minute is >= 100 and < 110 ? At((90, 51), (270, 50)) : At((270, 100)));
        Assert.IsTrue(middles.All(middle => middle is 26 or 27 or 28));
    }
}
