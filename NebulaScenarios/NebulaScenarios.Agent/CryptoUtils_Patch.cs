#region

using System.IO;
using System.Security.Cryptography;
using BepInEx;
using HarmonyLib;
using NebulaModel.Utils;

#endregion

namespace NebulaScenarios.Agent;

// All instances share one Wine documents folder and so one player.key; keep one per instance in its BepInEx config.
[HarmonyPatch(typeof(CryptoUtils))]
public static class CryptoUtils_Patch
{
    [HarmonyPrefix]
    [HarmonyPatch(nameof(CryptoUtils.GetOrCreateUserCert))]
    public static bool GetOrCreateUserCert_Prefix(ref RSA __result)
    {
        var keyFile = Path.Combine(Paths.ConfigPath, "scenario-player.key");
        __result = RSA.Create();
        if (File.Exists(keyFile))
        {
            __result.FromXmlString(File.ReadAllText(keyFile));
        }
        else
        {
            File.WriteAllText(keyFile, __result.ToXmlString(true));
        }
        return false;
    }
}
