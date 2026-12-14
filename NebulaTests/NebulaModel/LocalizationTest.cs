using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using NebulaModel.Utils;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace NebulaTests.NebulaModel;

[TestClass]
public class LocalizationTest
{
    [TestMethod]
    [DataRow(2052, "zh", "zh-CN")]
    [DataRow(1036, "fr", "fr-FR")]
    [DataRow(1031, "de", "de-DE")]
    [DataRow(1041, "ja", "ja-JP")]
    [DataRow(1042, "ko", "ko-KR")]
    [DataRow(3082, "es", "es-ES")]
    [DataRow(1049, "ru", "ru-RU")]
    public void ResolveCulture_PrefersOfficialIdAndSupportsCustomLocales(int lcid, string abbr, string culture)
    {
        TestAssert.AreEqual(culture, NebulaLocalization.ResolveCulture(lcid, "en"));
        TestAssert.AreEqual(culture, NebulaLocalization.ResolveCulture(0, abbr));
        TestAssert.AreEqual(culture, NebulaLocalization.ResolveCulture(0, culture));
    }

    [TestMethod]
    public void ResolveCulture_HandlesGameAliasesAndUnknownLanguages()
    {
        TestAssert.AreEqual("ja-JP", NebulaLocalization.ResolveCulture(0, "ja-JA"));
        TestAssert.AreEqual("ko-KR", NebulaLocalization.ResolveCulture(0, "ko-KO"));
        TestAssert.IsNull(NebulaLocalization.ResolveCulture(1033, "zh"));
        TestAssert.IsNull(NebulaLocalization.ResolveCulture(-1, "unknown"));
    }

    [TestMethod]
    public void FillMissing_PreservesExplicitEntriesAndExternalTranslations()
    {
        const string key = "Multiplayer";
        TestAssert.AreEqual(key, NebulaLocalization.FillMissing(key, key, 2052, hasExplicitTranslation: true));
        TestAssert.AreEqual("", NebulaLocalization.FillMissing(key, "", 2052, hasExplicitTranslation: true));
        TestAssert.AreEqual("Custom", NebulaLocalization.FillMissing(key, "Custom", 2052));
    }

    [TestMethod]
    public void FillMissing_LeavesEmptyAndUnrecognizedKeysAlone()
    {
        TestAssert.IsNull(NebulaLocalization.FillMissing(null, null, 2052));
        TestAssert.AreEqual("", NebulaLocalization.FillMissing("", "", 2052));
        TestAssert.IsNull(NebulaLocalization.FillMissing("OtherMod.Key", null, 1033));
        TestAssert.IsNull(NebulaLocalization.FillMissing("OtherMod.Key", null, 2052));
        TestAssert.AreEqual("Multiplayer", NebulaLocalization.FillMissing("Multiplayer", "Multiplayer", 1033));
        TestAssert.AreEqual("Multiplayer", NebulaLocalization.FillMissing("Multiplayer", "Multiplayer", -1));
        TestAssert.IsFalse(NebulaLocalization.TryTranslate("Multiplayer", 1033, out _));
    }

    [TestMethod]
    public void FillMissing_UsesChineseForMissingEntriesAndRestoresNullEnglishSlots()
    {
        const string key = "Multiplayer";
        TestAssert.AreEqual("多人游戏", NebulaLocalization.FillMissing(key, key, 2052));
        TestAssert.AreEqual("多人游戏", NebulaLocalization.FillMissing(key, null, 2052));
        TestAssert.AreEqual("多人游戏", NebulaLocalization.FillMissing(key, "", 0, "zh"));
        TestAssert.AreEqual(key, NebulaLocalization.FillMissing(key, null, 1033));
        TestAssert.AreEqual("共享沙土", NebulaLocalization.FillMissing("Sync Soil", "Sync Soil", 2052));
    }

    [TestMethod]
    [DataRow(2052, "zh", "多人游戏")]
    [DataRow(1036, "fr", "Multijoueur")]
    [DataRow(1031, "de", "Mehrspieler")]
    [DataRow(1041, "ja-JA", "マルチプレイ")]
    [DataRow(1042, "ko-KO", "멀티플레이")]
    [DataRow(3082, "es", "Multijugador")]
    [DataRow(1049, "ru", "Сетевая игра")]
    public void TryTranslate_LoadsEachOfficialDictionaryByIdAndAbbreviation(int lcid, string abbr, string expected)
    {
        TestAssert.IsTrue(NebulaLocalization.TryTranslate("Multiplayer", lcid, out var translation));
        TestAssert.AreEqual(expected, translation);
        TestAssert.AreEqual(expected, NebulaLocalization.FillMissing("Multiplayer", null, 0, abbr));
    }

    [TestMethod]
    public void EmbeddedDictionaries_HaveMatchingKeysAndValidFormats()
    {
        const string prefix = "NebulaModel.Localization.";
        var assembly = typeof(NebulaLocalization).Assembly;
        var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, string>),
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
        string[]? expectedKeys = null;
        foreach (var name in assembly.GetManifestResourceNames().Where(n =>
                     n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name);
            var dictionary = (Dictionary<string, string>)serializer.ReadObject(stream);
            TestAssert.IsNotEmpty(dictionary, name);
            expectedKeys ??= dictionary.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(expectedKeys, dictionary.Keys.ToArray(), name);
            foreach (var entry in dictionary)
            {
                var context = $"{name}: {entry.Key}";
                TestAssert.IsFalse(string.IsNullOrWhiteSpace(entry.Key), context);
                TestAssert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), context);
                CollectionAssert.AreEquivalent(Placeholders(entry.Key), Placeholders(entry.Value), context);
                string.Format(entry.Key, 0, 1, 2, 3);
                string.Format(entry.Value, 0, 1, 2, 3);
            }
        }
    }

    private static string[] Placeholders(string text) => Regex.Matches(text, @"\{\d+[^{}]*\}")
        .Cast<Match>().Select(match => match.Value).ToArray();
}
