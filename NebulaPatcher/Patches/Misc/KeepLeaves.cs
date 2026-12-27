#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using NebulaModel.Logger;

#endregion

namespace NebulaPatcher.Patches.Misc;

// HarmonyX 2.6 to 2.11 (BepInEx 5.4.20 to 5.4.23) drops a leave next to an exception block marker when it rebuilds a transpiled
// method, and the block's own leave to its end takes its place (BepInEx/HarmonyX#96, fixed in 2.12). Where the dropped leave jumps
// elsewhere, e.g. past an else branch, the method runs code it should skip. A nop after such a leave keeps it.
internal static class KeepLeaves
{
    // Adds Transpiler last to each method Nebula transpiles whose original has such a leave. Does nothing on other HarmonyX versions.
    internal static void Apply(Harmony harmony)
    {
        var version = typeof(Harmony).Assembly.GetName().Version;
        if (version < new System.Version(2, 6) || version >= new System.Version(2, 12))
        {
            return;
        }
        var keep = new HarmonyMethod(AccessTools.Method(typeof(KeepLeaves), nameof(Transpiler))) { priority = Priority.Last };
        foreach (var method in harmony.GetPatchedMethods().ToList())
        {
            try
            {
                if (Harmony.GetPatchInfo(method)?.Transpilers.Any(patch => patch.owner == harmony.Id) != true ||
                    !JumpsElsewhere(PatchProcessor.GetOriginalInstructions(method)))
                {
                    continue;
                }
                harmony.Patch(method, transpiler: keep);
                Log.Debug($"Kept the leaves of {method.DeclaringType?.Name}.{method.Name}");
            }
            catch (Exception e)
            {
                // Back to the method as Nebula's own patches left it.
                harmony.Unpatch(method, keep.method);
                Log.Warn($"Could not keep the leaves of {method.DeclaringType?.Name}.{method.Name}: {e.Message}");
            }
        }
    }

    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        for (var index = code.Count - 1; index >= 0; index--)
        {
            if (!NeedsNop(code, index))
            {
                continue;
            }
            var added = new List<CodeInstruction> { new(OpCodes.Nop) };
            // A leave that ends a handler hands its end markers to a second nop, so the first one keeps them off its neighbour.
            if (code[index].blocks.Count > 0)
            {
                added.Add(new CodeInstruction(OpCodes.Nop) { blocks = code[index].blocks });
                code[index].blocks = new List<ExceptionBlock>();
            }
            code.InsertRange(index + 1, added);
        }
        return code;
    }

    // Whether a leave that needs the nop jumps somewhere other than right after the end of its exception block.
    private static bool JumpsElsewhere(List<CodeInstruction> code)
    {
        for (var index = 0; index < code.Count; index++)
        {
            if (!NeedsNop(code, index))
            {
                continue;
            }
            var end = code[index].blocks.Count > 0 ? index : -1;
            for (int at = index + 1, depth = 0; end < 0 && at < code.Count; at++)
            {
                foreach (var block in code[at].blocks)
                {
                    if (block.blockType == ExceptionBlockType.BeginExceptionBlock)
                    {
                        depth++;
                    }
                    else if (block.blockType == ExceptionBlockType.EndExceptionBlock && depth-- == 0)
                    {
                        end = at;
                        break;
                    }
                }
            }
            if (end + 1 >= code.Count || !code[end + 1].labels.Contains((Label)code[index].operand))
            {
                return true;
            }
        }
        return false;
    }

    // A leave HarmonyX drops (it ends a handler, or the next instruction carries a marker) and a nop after it keeps.
    private static bool NeedsNop(List<CodeInstruction> code, int index)
    {
        var leave = code[index];
        return (leave.opcode == OpCodes.Leave || leave.opcode == OpCodes.Leave_S) &&
               leave.blocks.All(block => block.blockType == ExceptionBlockType.EndExceptionBlock) &&
               (leave.blocks.Count > 0 || index + 1 < code.Count && code[index + 1].blocks.Count > 0);
    }
}
