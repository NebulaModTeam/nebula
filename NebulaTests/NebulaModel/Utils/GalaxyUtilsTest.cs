using NebulaModel.Utils;
// Same alias as the other tests: a Unity assembly also defines Assert
using UnitTesting = Microsoft.VisualStudio.TestTools.UnitTesting;

namespace NebulaTests.NebulaModel.Utils;

[TestClass]
public class GalaxyUtilsTest
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(64)]
    [DataRow(255)]
    public void AstroTableLength_KeepsVanillaLength(int starCount)
    {
        UnitTesting.Assert.AreEqual(25700, GalaxyUtils.AstroTableLength(starCount));
    }

    [TestMethod]
    [DataRow(256)]
    [DataRow(1024)]
    [DataRow(2048)]
    public void AstroTableLength_FitsEveryPlanetOfTheLastStar(int starCount)
    {
        var length = GalaxyUtils.AstroTableLength(starCount);
        UnitTesting.Assert.IsGreaterThan(starCount * 100 + 99, length);
    }

    [TestMethod]
    public void FitAstroTable_MakesAMissingTable()
    {
        int[] table = null;
        GalaxyUtils.FitAstroTable(ref table, 64);
        UnitTesting.Assert.AreEqual(25700, table.Length);
    }

    [TestMethod]
    public void FitAstroTable_GrowsATableOfASmallerGalaxy()
    {
        var table = new int[25700];
        table[25699] = 7;
        GalaxyUtils.FitAstroTable(ref table, 1024);
        UnitTesting.Assert.AreEqual(GalaxyUtils.AstroTableLength(1024), table.Length);
        UnitTesting.Assert.AreEqual(7, table[25699]);
    }

    [TestMethod]
    public void FitAstroTable_KeepsATableThatFits()
    {
        var table = new int[GalaxyUtils.AstroTableLength(1024)];
        var kept = table;
        GalaxyUtils.FitAstroTable(ref table, 64);
        UnitTesting.Assert.AreSame(kept, table);
    }
}
