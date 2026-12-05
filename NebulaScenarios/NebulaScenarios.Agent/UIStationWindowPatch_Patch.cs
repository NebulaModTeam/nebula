#region

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

#endregion

namespace NebulaScenarios.Agent;

// Nebula's own station window patch, so the Pointer can release the button that sends slider changes.
[HarmonyPatch]
public static class UIStationWindowPatch_Patch
{
    public static MethodBase TargetMethod()
    {
        return AccessTools.Method("NebulaPatcher.Patches.Dynamic.UIStationWindow_Patch:_OnUpdate_Prefix");
    }

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return Pointer.ReadPointer(instructions, 1);
    }
}
