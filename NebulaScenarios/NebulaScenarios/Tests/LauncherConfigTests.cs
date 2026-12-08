namespace NebulaScenarios.Tests;

[TestClass]
public class LauncherConfigTests
{
    [TestMethod]
    public void Parse_FillsScriptsFolder()
    {
        var config = LauncherConfig.Parse("""{ "start": ["{scripts}/instance.ps1", "{name}"], "stop": ["sh", "{scripts}/stop.sh"] }""", "test");

        Assert.IsTrue(File.Exists(config.Start[0]), config.Start[0]);
        Assert.IsTrue(File.Exists(config.Stop[1]), config.Stop[1]);
        Assert.AreEqual("{name}", config.Start[1]);
    }

    [TestMethod]
    public void Parse_SingleBackslashExplainsTheFix()
    {
        var e = Assert.ThrowsExactly<InvalidDataException>(() => LauncherConfig.Parse("""{ "start": ["D:\Github\instance.ps1"] }""", "launcher.json"));

        StringAssert.Contains(e.Message, "launcher.json is not valid JSON");
        StringAssert.Contains(e.Message, "C:/DSP");
    }
}
