using NebulaAPI;
using NebulaAPI.Interfaces;
using NebulaModel.Networking;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace NebulaTests.NebulaModel.Networking;

[TestClass]
public class MultiplayerModsTest
{
    private sealed class Adapter : IMultiplayerModWithSettings
    {
        public string Version { get; set; } = "1";
        public int Setting { get; set; }
        public bool CheckVersion(string hostVersion, string clientVersion) => hostVersion == clientVersion;
        public void Export(BinaryWriter w) => w.Write(Setting);
        public void Import(BinaryReader r) => Setting = r.ReadInt32();
    }

    [TestMethod]
    public void RegistrationValidatesGuidAndInstance()
    {
        var registry = new MultiplayerModRegistry();
        var adapter = new Adapter();
        TestAssert.ThrowsExactly<ArgumentException>(() => registry.Register(null, adapter, null));
        TestAssert.ThrowsExactly<ArgumentException>(() => registry.Register("", adapter, null));
        TestAssert.ThrowsExactly<ArgumentException>(() => registry.Register(" \t", adapter, null));
        TestAssert.ThrowsExactly<ArgumentNullException>(() => registry.Register("mod", null, null));
        TestAssert.ThrowsExactly<ArgumentNullException>(() => registry.Unregister("mod", null));
    }

    [TestMethod]
    public void RegistrationAndRemovalRequireTheSameInstance()
    {
        var registry = new MultiplayerModRegistry();
        var adapter = new Adapter();
        var other = new Adapter();
        TestAssert.IsFalse(registry.Register("mod", adapter, other));
        TestAssert.IsTrue(registry.Register("mod", adapter, null));
        TestAssert.IsTrue(registry.Register("mod", adapter, null));
        TestAssert.IsFalse(registry.Register("mod", other, null));
        TestAssert.IsTrue(registry.Register("Mod", other, null));
        TestAssert.IsFalse(registry.Unregister("mod", other));
        var snapshot = registry.Snapshot();
        TestAssert.IsTrue(registry.Unregister("mod", adapter));
        TestAssert.IsFalse(registry.Unregister("mod", adapter));
        TestAssert.HasCount(1, registry.Snapshot());
        TestAssert.AreSame(adapter, snapshot["mod"]);
        TestAssert.AreSame(other, snapshot["Mod"]);
    }

    [TestMethod]
    public void PluginWinsOverAdapterAndAdapterWinsOverDependencyVersion()
    {
        var registry = new MultiplayerModRegistry();
        var plugin = new Adapter();
        var adapter = new Adapter();
        registry.Register("plugin", adapter, null);
        registry.Register("dependency", adapter, null);
        registry.Register("runtime", adapter, null);
        var version = new System.Version(1, 2, 3);
        var mods = new MultiplayerMods([("plugin", plugin, version), ("dependency", null, version),
            ("legacy", null, version), ("ordinary", null, null)], registry.Snapshot());

        adapter.Version = "2";
        TestAssert.HasCount(4, mods.Entries);
        TestAssert.AreSame(plugin, mods.Entries["plugin"]);
        TestAssert.AreSame(adapter, mods.Entries["dependency"]);
        TestAssert.AreEqual("2", mods.Entries["runtime"].Version);
        TestAssert.IsFalse(mods.Entries.ContainsKey("ordinary"));
        var legacy = mods.Entries["legacy"];
        TestAssert.AreEqual("1.2.3", legacy.Version);
        TestAssert.IsTrue(legacy.CheckVersion(legacy.Version, "1.2.3"));
        TestAssert.IsFalse(legacy.CheckVersion(legacy.Version, "2"));
    }

    [TestMethod]
    public void VersionStreamContainsOneCurrentVersionPerGuid()
    {
        var registry = new MultiplayerModRegistry();
        var adapter = new Adapter();
        registry.Register("mod", adapter, null);
        var mods = new MultiplayerMods([("mod", null, new System.Version(1, 2))], registry.Snapshot());
        registry.Unregister("mod", adapter);
        adapter.Version = "2+content";
        using var writer = new BinaryUtils.Writer();
        mods.WriteVersions(writer.BinaryWriter);
        using var reader = new BinaryUtils.Reader(writer.CloseAndGetBytes());
        TestAssert.HasCount(1, mods.Entries);
        TestAssert.AreEqual("mod", reader.BinaryReader.ReadString());
        TestAssert.AreEqual("2+content", reader.BinaryReader.ReadString());
        TestAssert.AreEqual(-1, reader.BinaryReader.BaseStream.ReadByte());
    }

    [TestMethod]
    public void SettingsRoundTripUsesGuidAndPayloadForEachSettingsMod()
    {
        var registry = new MultiplayerModRegistry();
        registry.Register("runtime", new Adapter { Setting = 42 }, null);
        var host = new MultiplayerMods([("plugin", new Adapter { Setting = 7 }, null),
            ("legacy", null, new System.Version(1, 2))], registry.Snapshot());
        using var writer = new BinaryUtils.Writer();
        var count = host.ExportSettings(writer.BinaryWriter);
        var data = writer.CloseAndGetBytes();
        TestAssert.AreEqual(2, count);
        using var wire = new BinaryUtils.Reader(data);
        TestAssert.AreEqual("plugin", wire.BinaryReader.ReadString());
        TestAssert.AreEqual(7, wire.BinaryReader.ReadInt32());
        TestAssert.AreEqual("runtime", wire.BinaryReader.ReadString());
        TestAssert.AreEqual(42, wire.BinaryReader.ReadInt32());

        var plugin = new Adapter();
        var runtime = new Adapter();
        var client = new MultiplayerMods([("runtime", runtime, null), ("plugin", plugin, null)],
            new Dictionary<string, IMultiplayerMod>());
        using var reader = new BinaryUtils.Reader(data);
        client.ImportSettings(reader.BinaryReader, count);
        TestAssert.AreEqual(7, plugin.Setting);
        TestAssert.AreEqual(42, runtime.Setting);
    }
}
