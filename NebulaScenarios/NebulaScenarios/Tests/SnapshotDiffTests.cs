using NebulaScenarios.Contracts;

namespace NebulaScenarios.Tests;

[TestClass]
public class SnapshotDiffTests
{
    [TestMethod]
    public void Compare_DifferentValue_NamesAreaKeyAndBothPeers()
    {
        var host = Snapshot(("planet 1", "entity 2", "proto 2001"));
        var client = Snapshot(("planet 1", "entity 2", "proto 2002"));

        var diffs = SnapshotDiff.Compare([("host", host), ("clientA", client)]);

        CollectionAssert.AreEqual(new[] { "planet 1 entity 2: host proto 2001, clientA proto 2002" }, diffs);
    }

    [TestMethod]
    public void Compare_KeyOnOneSide_ReportsItMissing()
    {
        var host = Snapshot(("planet 1", "entity 2", "proto 2001"));
        var client = Snapshot(("planet 1", "entity 3", "proto 2001"));

        var diffs = SnapshotDiff.Compare([("host", host), ("clientA", client)]);

        CollectionAssert.AreEqual(new[]
        {
            "planet 1 entity 2: host proto 2001, clientA missing",
            "planet 1 entity 3: host missing, clientA proto 2001"
        }, diffs);
    }

    [TestMethod]
    public void Compare_AreaLoadedOnHostOnly_IsSkipped()
    {
        var host = Snapshot(("planet 1", "entity 2", "proto 2001"), ("planet 2", "entity 1", "proto 2001"));
        var client = Snapshot(("planet 1", "entity 2", "proto 2001"));

        Assert.IsEmpty(SnapshotDiff.Compare([("host", host), ("clientA", client)]));
    }

    [TestMethod]
    public void Compare_NoAreaInCommon_IsADiff()
    {
        var host = Snapshot(("planet 1", "entity 2", "proto 2001"));
        var client = Snapshot(("planet 2", "entity 2", "proto 2001"));

        var diffs = SnapshotDiff.Compare([("host", host), ("clientA", client)]);

        CollectionAssert.AreEqual(new[] { "clientA has no area in common with host" }, diffs);
    }

    private static Snapshot Snapshot(params (string Area, string Key, string Value)[] entries)
    {
        var snapshot = new Snapshot();
        foreach (var (area, key, value) in entries)
        {
            if (!snapshot.Areas.TryGetValue(area, out var values))
            {
                snapshot.Areas[area] = values = [];
            }
            values[key] = value;
        }
        return snapshot;
    }
}
