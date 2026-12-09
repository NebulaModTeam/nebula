using NebulaScenarios.Contracts;

namespace NebulaScenarios.Tests;

[TestClass]
public class PlayerViewDiffTests
{
    [TestMethod]
    public void Compare_SamePlaceWithinTolerance_NoDiff()
    {
        var actual = View(103, [10f, 20f, 30f], [1000.0, 2000.0, 3000.0], 0);
        var seen = View(103, [10.5f, 20f, 30f], [1000.0, 2002.0, 3000.0], 0);

        Assert.IsEmpty(PlayerViewDiff.Compare(actual, seen, "client A"));
    }

    [TestMethod]
    public void Compare_OtherPlanet_NamesBothPlanets()
    {
        var diffs = PlayerViewDiff.Compare(View(103, [0f, 0f, 0f], [0.0, 0.0, 0.0], 0), View(104, [0f, 0f, 0f], [0.0, 0.0, 0.0], 0), "host");

        CollectionAssert.AreEqual(new[] { "host sees player on planet 104, it is on planet 103" }, diffs);
    }

    [TestMethod]
    public void Compare_FarOnPlanet_ReportsDistance()
    {
        var diffs = PlayerViewDiff.Compare(View(103, [0f, 0f, 0f], [0.0, 0.0, 0.0], 0), View(103, [0f, 3f, 0f], [0.0, 3.0, 0.0], 0), "host");

        CollectionAssert.AreEqual(new[] { "host sees player 3.0 m from where it stands on planet 103" }, diffs);
    }

    [TestMethod]
    public void Compare_UniverseDriftOnMovingPlanet_IsAllowedBySpeed()
    {
        var actual = View(103, [0f, 0f, 0f], [0.0, 0.0, 0.0], 300);
        var seen = View(103, [0f, 0f, 0f], [250.0, 0.0, 0.0], 300);

        Assert.IsEmpty(PlayerViewDiff.Compare(actual, seen, "host"));
    }

    [TestMethod]
    public void Compare_UniverseDriftInSpace_IsReported()
    {
        var diffs = PlayerViewDiff.Compare(View(0, null, [0.0, 0.0, 0.0], 0), View(0, null, [250.0, 0.0, 0.0], 0), "host");

        CollectionAssert.AreEqual(new[] { "host sees player 250 m from where it is in the universe, more than 5 m" }, diffs);
    }

    [TestMethod]
    public void Compare_NoPositionReceived_IsReported()
    {
        var diffs = PlayerViewDiff.Compare(View(103, [0f, 0f, 0f], [0.0, 0.0, 0.0], 0), View(103, null, null, 0), "host");

        Assert.HasCount(2, diffs);
    }

    [TestMethod]
    public void Compare_WarpingAndDeadDiffer_BothReported()
    {
        var actual = View(0, null, [0.0, 0.0, 0.0], 0);
        actual.Warping = true;
        var seen = View(0, null, [0.0, 0.0, 0.0], 0);
        seen.Alive = false;

        CollectionAssert.AreEqual(new[] { "host sees player dead, it is alive", "host sees player not warping, it is warping" },
            PlayerViewDiff.Compare(actual, seen, "host"));
    }

    [TestMethod]
    public void Compare_UniverseNotAsked_IgnoresIt()
    {
        var diffs = PlayerViewDiff.Compare(View(0, null, [0.0, 0.0, 0.0], 0), View(0, null, [250.0, 0.0, 0.0], 0), "host", false);

        Assert.IsEmpty(diffs);
    }

    private static PlayerView View(int planet, float[]? position, double[]? universe, double speed)
    {
        return new PlayerView { Name = "player", PlanetId = planet, Position = position!, UPosition = universe!, Speed = speed, Alive = true };
    }
}
