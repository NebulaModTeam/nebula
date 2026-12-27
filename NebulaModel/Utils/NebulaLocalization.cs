#region

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.Serialization.Json;

#endregion

namespace NebulaModel.Utils;

public static class NebulaLocalization
{
    private static readonly ConcurrentDictionary<string, Lazy<Dictionary<string, string>>> translations = new(StringComparer.Ordinal);

    public static string FillMissing(string key, string currentTranslation, int lcid, string languageAbbr = null,
        bool hasExplicitTranslation = false)
    {
        // A translation table can explicitly opt into the English text, even when it equals the key.
        if (hasExplicitTranslation || string.IsNullOrEmpty(key) ||
            (!string.IsNullOrEmpty(currentTranslation) && !string.Equals(currentTranslation, key, StringComparison.Ordinal)))
        {
            return currentTranslation;
        }

        if (lcid == 1033)
        {
            // A mod may have added the key with a null English slot. Only repair Nebula's own keys.
            return currentTranslation ?? (TryTranslate(key, 2052, out _) ? key : null);
        }

        return TryTranslate(key, lcid, out var translation, languageAbbr) ? translation : currentTranslation;
    }

    public static bool TryTranslate(string key, int lcid, out string translation, string languageAbbr = null)
    {
        translation = null;
        var culture = ResolveCulture(lcid, languageAbbr);
        if (culture == null || string.IsNullOrEmpty(key)) return false;

        var dictionary = translations.GetOrAdd(culture, name => new Lazy<Dictionary<string, string>>(() => Load(name))).Value;
        return dictionary != null && dictionary.TryGetValue(key, out translation);
    }

    public static string ResolveCulture(int lcid, string languageAbbr = null) => lcid switch
    {
        1033 => null,
        2052 => "zh-CN",
        1036 => "fr-FR",
        1031 => "de-DE",
        1041 => "ja-JP",
        1042 => "ko-KR",
        3082 => "es-ES",
        1049 => "ru-RU",
        _ => languageAbbr?.ToLowerInvariant() switch
        {
            "zh" or "zh-cn" => "zh-CN",
            "fr" or "fr-fr" => "fr-FR",
            "de" or "de-de" => "de-DE",
            "ja" or "ja-jp" or "ja-ja" => "ja-JP",
            "ko" or "ko-kr" or "ko-ko" => "ko-KR",
            "es" or "es-es" => "es-ES",
            "ru" or "ru-ru" => "ru-RU",
            _ => null
        }
    };

    private static Dictionary<string, string> Load(string culture)
    {
        using var stream = typeof(NebulaLocalization).Assembly.GetManifestResourceStream($"NebulaModel.Localization.{culture}.json");
        if (stream == null) return null;

        var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, string>),
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
        return (Dictionary<string, string>)serializer.ReadObject(stream);
    }
}
