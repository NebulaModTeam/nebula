#region

using System.Collections.Generic;
using HarmonyLib;

#endregion

namespace NebulaScenarios.Agent;

[HarmonyPatch(typeof(BuildTool))]
public static class BuildTool_Patch
{
    [HarmonyTranspiler]
    [HarmonyPatch(nameof(BuildTool._GameTick))]
    public static IEnumerable<CodeInstruction> _GameTick_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return Pointer.ReadPointer(instructions, 1);
    }
}
