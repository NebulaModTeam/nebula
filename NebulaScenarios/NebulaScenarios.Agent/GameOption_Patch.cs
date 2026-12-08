#region

using HarmonyLib;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// A small window instead of the display options, so several instances run cheaply on one machine. The game applies
// its options again while loading, after the agent started.
[HarmonyPatch(typeof(GameOption), nameof(GameOption.Apply))]
public static class GameOption_Patch
{
    private const int Width = 640;
    private const int Height = 360;

    // Also frees the cursor, which the full screen modes keep in the window.
    [HarmonyPrefix]
    public static void Apply_Prefix(ref GameOption __instance)
    {
        __instance.displayMode = EOptionDisplayMode.Windowed;
    }

    // Apply falls back to a display mode's size when ours is not one.
    [HarmonyPostfix]
    public static void Apply_Postfix()
    {
        Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
    }
}
