#region

using HarmonyLib;

#endregion

namespace NebulaScenarios.Agent;

[HarmonyPatch(typeof(VFInput))]
public static class VFInput_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(VFInput._buildConfirm), MethodType.Getter)]
    public static void _buildConfirm_Postfix(ref VFInput.InputValue __result)
    {
        Pointer.OverrideButton(ref __result);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(VFInput._warpKey), MethodType.Getter)]
    public static void _warpKey_Postfix(ref bool __result)
    {
        __result |= Travel.TakeWarpKey();
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(VFInput._sailSpeedUp), MethodType.Getter)]
    public static void _sailSpeedUp_Postfix(ref bool __result)
    {
        __result |= Pilot.Boost;
    }
}
