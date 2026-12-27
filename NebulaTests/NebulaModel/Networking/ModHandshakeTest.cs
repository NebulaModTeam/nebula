using System.Text;
using NebulaAPI.Interfaces;
using NebulaModel.Networking;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace NebulaTests.NebulaModel.Networking;

[TestClass]
public class ModHandshakeTest
{
    private sealed class SettingsMod : IMultiplayerModWithSettings
    {
        public string Version => "1";
        public int Value { get; set; }
        public bool CheckVersion(string hostVersion, string clientVersion) => hostVersion == clientVersion;
        public void Export(BinaryWriter w)
        {
            if (Value < 0) throw new InvalidOperationException("Invalid setting");
            w.Write(Value);
        }
        public void Import(BinaryReader r)
        {
            Value = r.ReadInt32();
            if (Value < 0) throw new InvalidDataException("Invalid setting");
        }
    }

    private sealed class DetailedMod : IMultiplayerModWithVersionReason
    {
        public string Version => "2";
        public bool CheckVersion(string hostVersion, string clientVersion) => throw new NotSupportedException();
        public bool CheckVersion(string hostVersion, string clientVersion, out string reason)
        {
            reason = $"Expected {hostVersion}; received {clientVersion}";
            return false;
        }
    }

    [TestMethod]
    public void VersionCheckUsesOnlyTheSupportedOverload()
    {
        TestAssert.IsTrue(ModHandshake.CheckVersion(new SettingsMod(), "1", "1", out var reason));
        TestAssert.IsNull(reason);
        TestAssert.IsFalse(ModHandshake.CheckVersion(new DetailedMod(), "2", "1", out reason));
        TestAssert.AreEqual("Expected 2; received 1", reason);
    }

    [TestMethod]
    public void VersionMismatchPreservesLegacyFieldsAndOptionalText()
    {
        var legacy = ModHandshake.VersionMismatch("mod", "1", "2");
        TestAssert.AreEqual("mod;1;2", legacy);
        TestAssert.IsTrue(ModHandshake.TryParseVersionMismatch(legacy, out var fields));
        TestAssert.HasCount(3, fields);
        const string reason = "Check {0}; compare A;B";
        var detailed = ModHandshake.VersionMismatch("mod", "1", "2", reason);
        TestAssert.AreEqual(legacy + ";" + reason, detailed);
        TestAssert.IsTrue(ModHandshake.TryParseVersionMismatch(detailed, out fields));
        TestAssert.HasCount(4, fields);
        TestAssert.AreEqual(reason, fields[3]);
        TestAssert.AreEqual("mod;1,a;2,b", ModHandshake.VersionMismatch("mod", "1;a", "2;b", " "));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("short")]
    [DataRow("mod;1")]
    public void IncompleteMismatchFallsBackToGenericMessage(string message)
    {
        TestAssert.IsFalse(ModHandshake.TryParseVersionMismatch(message, out _));
    }

    [TestMethod]
    public void CloseReasonRespectsUtf8Boundaries()
    {
        var ascii = new string('a', 123);
        TestAssert.AreEqual(ascii, ModHandshake.Truncate(ascii));
        TestAssert.AreEqual(ascii, ModHandshake.Truncate(ascii + "b"));
        var chinese = new string('中', 41);
        TestAssert.AreEqual(chinese, ModHandshake.Truncate(chinese + "文"));
        TestAssert.AreEqual(ascii.Substring(0, 120) + "中", ModHandshake.Truncate(ascii.Substring(0, 120) + "中文"));
        TestAssert.AreEqual(ascii.Substring(0, 121), ModHandshake.Truncate(ascii.Substring(0, 121) + "中"));
        TestAssert.AreEqual(ascii.Substring(0, 119) + "😀", ModHandshake.Truncate(ascii.Substring(0, 119) + "😀!"));
        TestAssert.AreEqual(ascii.Substring(0, 120), ModHandshake.Truncate(ascii.Substring(0, 120) + "😀"));
    }

    [TestMethod]
    public void LongVersionsLeaveRoomForAllFields()
    {
        var guid = new string('g', 35);
        var client = "1.0.0+hash." + new string('a', 64);
        var host = "1.0.0+hash." + new string('b', 64);
        TestAssert.AreEqual(187, Encoding.UTF8.GetByteCount($"{guid};{client};{host}"));
        var message = ModHandshake.VersionMismatch(guid, client, host, "内容不同😀; check mods");
        TestAssert.IsLessThanOrEqualTo(123, Encoding.UTF8.GetByteCount(message));
        TestAssert.IsTrue(ModHandshake.TryParseVersionMismatch(message, out var fields));
        TestAssert.AreEqual(guid, fields[0]);
        TestAssert.StartsWith("1.0.0+hash.a", fields[1]);
        TestAssert.StartsWith("1.0.0+hash.b", fields[2]);
        TestAssert.AreEqual("内容不同😀; check mods", fields[3]);
    }

    [TestMethod]
    public void OversizedUnicodeFieldsStayWellFormed()
    {
        var text = string.Concat(Enumerable.Repeat("文😀", 50));
        var message = ModHandshake.VersionMismatch(text, text, text, text);
        TestAssert.IsLessThanOrEqualTo(123, Encoding.UTF8.GetByteCount(message));
        TestAssert.IsTrue(ModHandshake.TryParseVersionMismatch(message, out var fields));
        TestAssert.HasCount(4, fields);
        foreach (var field in fields)
        {
            TestAssert.IsFalse(string.IsNullOrEmpty(field));
            TestAssert.StartsWith(field, text);
        }
    }

    private static byte[] Settings(params (string Guid, int Value)[] entries)
    {
        using var writer = new BinaryUtils.Writer();
        foreach (var (guid, value) in entries)
        {
            writer.BinaryWriter.Write(guid);
            writer.BinaryWriter.Write(value);
        }
        return writer.CloseAndGetBytes();
    }

    [TestMethod]
    public void EmptyAndPopulatedSettingsImportSuccessfully()
    {
        var mod = new SettingsMod();
        TestAssert.IsTrue(ModHandshake.TryImportModSettings(Settings(), 0, _ => mod, out _, out _));
        var data = ModHandshake.ExportSettings([("ordinary", null), ("mod", new SettingsMod { Value = 17 })], out var count);
        TestAssert.AreEqual(1, count);
        TestAssert.IsTrue(ModHandshake.TryImportModSettings(data, count, _ => mod, out _, out var error));
        TestAssert.IsNull(error);
        TestAssert.AreEqual(17, mod.Value);
    }

    [TestMethod]
    public void ExportFailurePreservesGuidAndOriginalException()
    {
        var error = TestAssert.ThrowsExactly<InvalidDataException>(() => ModHandshake.ExportSettings(
            [("good", new SettingsMod()), ("broken", new SettingsMod { Value = -1 })], out _));
        TestAssert.Contains("broken", error.Message);
        TestAssert.IsInstanceOfType<InvalidOperationException>(error.InnerException);
    }

    [TestMethod]
    public void MissingHandlerStopsBeforeNextMod()
    {
        var data = Settings(("missing", 1), ("next", 2));
        var calls = 0;
        TestAssert.IsFalse(ModHandshake.TryImportModSettings(data, 2, _ => { calls++; return null; }, out var guid, out var error));
        TestAssert.AreEqual("missing", guid);
        TestAssert.IsInstanceOfType<InvalidDataException>(error);
        TestAssert.AreEqual(1, calls);
    }

    [TestMethod]
    public void ImportExceptionIdentifiesFailingModAndStopsTheStream()
    {
        var data = Settings(("first", 1), ("bad", -1), ("next", 3));
        var mod = new SettingsMod();
        TestAssert.IsFalse(ModHandshake.TryImportModSettings(data, 3, _ => mod, out var guid, out var error));
        TestAssert.AreEqual("bad", guid);
        TestAssert.AreEqual("Invalid setting", error.Message);
        TestAssert.AreEqual(-1, mod.Value);
    }

    [TestMethod]
    public void CorruptDataAndWrongCountsAreRejected()
    {
        var mod = new SettingsMod();
        var data = Settings(("mod", 1));
        TestAssert.IsFalse(ModHandshake.TryImportModSettings([1, 2, 3], 1, _ => mod, out _, out _));
        TestAssert.IsFalse(ModHandshake.TryImportModSettings(data, -1, _ => mod, out _, out _));
        TestAssert.IsFalse(ModHandshake.TryImportModSettings(data, 0, _ => mod, out _, out _));
        TestAssert.IsFalse(ModHandshake.TryImportModSettings(data, 2, _ => mod, out var guid, out _));
        TestAssert.IsNull(guid);
    }
}
