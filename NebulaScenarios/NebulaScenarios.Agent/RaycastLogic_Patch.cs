#region

using System.Collections.Generic;
using HarmonyLib;

#endregion

namespace NebulaScenarios.Agent;

[HarmonyPatch(typeof(RaycastLogic))]
public static class RaycastLogic_Patch
{
    [HarmonyTranspiler]
    [HarmonyPatch(nameof(RaycastLogic.GameTick))]
    public static IEnumerable<CodeInstruction> GameTick_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return Pointer.ReadPointer(instructions, 2);
    }
}
