namespace NebulaScenarios.Tests;

[TestClass]
public class InventoriesTests
{
    [TestMethod]
    public void Diff_KeepsOnlyChangedItems()
    {
        var before = new Dictionary<int, int> { [2201] = 3, [1001] = 20 };
        var after = new Dictionary<int, int> { [2201] = 2, [1001] = 20, [1101] = 5 };

        CollectionAssert.AreEquivalent(new Dictionary<int, int> { [2201] = -1, [1101] = 5 }, Inventories.Diff(before, after));
    }

    [TestMethod]
    public void Diff_ItemGoneCountsAsLost()
    {
        var diff = Inventories.Diff(new Dictionary<int, int> { [2201] = 1 }, []);

        CollectionAssert.AreEquivalent(new Dictionary<int, int> { [2201] = -1 }, diff);
    }

    [TestMethod]
    public void Format_SignedNamedAndSorted()
    {
        Assert.AreEqual("+5 item 1101, -1 Tesla tower", Inventories.Format(new Dictionary<int, int> { [2201] = -1, [1101] = 5 }));
        Assert.AreEqual("nothing", Inventories.Format([]));
    }
}
