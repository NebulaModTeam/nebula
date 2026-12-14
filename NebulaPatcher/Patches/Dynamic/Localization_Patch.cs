#region

using HarmonyLib;
using NebulaModel.Utils;

#endregion

namespace NebulaPatcher.Patches.Dynamic;

[HarmonyPatch(typeof(Localization), nameof(Localization.Translate), typeof(string))]
internal static class Localization_Patch
{
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(string s, ref string __result)
    {
        if (!Localization.Loaded || string.IsNullOrEmpty(s)) return;

        var lcid = Localization.CurrentLanguageLCID;
        if (lcid == 1033 && __result != null) return;

        __result = NebulaLocalization.FillMissing(s, __result, lcid, Localization.CurrentLanguage?.abbr,
            hasExplicitTranslation: Localization.CanTranslate(s));
    }
}
