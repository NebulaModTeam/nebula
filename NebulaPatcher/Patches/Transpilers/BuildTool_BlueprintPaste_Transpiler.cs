#region

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NebulaAPI;
using NebulaModel;
using NebulaModel.Logger;
using NebulaModel.Packets.Factory.Foundation;
using NebulaModel.Packets.Players;
using NebulaWorld;

#endregion

namespace NebulaPatcher.Patches.Transpilers;

[HarmonyPatch(typeof(BuildTool_BlueprintPaste))]
internal class BuildTool_BlueprintPaste_Transpiler
{
    [HarmonyTranspiler]
    [HarmonyPatch(nameof(BuildTool_BlueprintPaste.CreatePrebuilds))]
    private static IEnumerable<CodeInstruction> CreatePrebuilds_Transpiler(IEnumerable<CodeInstruction> instructions,
        ILGenerator il)
    {
        /*
         * Inserts
         *  if(!Multiplayer.IsActive)
         * Before trying to take items, so that all prebuilds are assumed to require items while in MP
         */
        var codeInstructions = instructions as CodeInstruction[] ?? instructions.ToArray();
        var matcher = new CodeMatcher(codeInstructions, il)
            .MatchForward(true,
                new CodeMatch(i => i.IsLdloc()), // count
                new CodeMatch(OpCodes.Ldc_I4_1),
                new CodeMatch(OpCodes.Ceq),
                new CodeMatch(OpCodes.Brfalse)
            );

        if (matcher.IsInvalid)
        {
            Log.Error(
                "BuildTool_BlueprintPaste.CreatePrebuilds_Transpiler failed. Mod version not compatible with game version.");
            return codeInstructions;
        }

        var jumpOperand = matcher.Instruction.operand;

        matcher = matcher
            .MatchBack(false,
                new CodeMatch(i => i.IsLdloc()),
                new CodeMatch(i => i.opcode == OpCodes.Ldfld && ((FieldInfo)i.operand).Name == "item"),
                new CodeMatch(i => i.opcode == OpCodes.Ldfld && ((FieldInfo)i.operand).Name == "ID"),
                new CodeMatch(i => i.IsStloc())
            );

        if (!matcher.IsInvalid)
        {
            return matcher
                .InsertAndAdvance(HarmonyLib.Transpilers.EmitDelegate(() => Multiplayer.IsActive))
                .InsertAndAdvance(new CodeInstruction(OpCodes.Brtrue, jumpOperand))
                .InstructionEnumeration();
        }
        Log.Error(
            "BuildTool_BlueprintPaste.CreatePrebuilds_Transpiler 2 failed. Mod version not compatible with game version.");
        return codeInstructions;
    }

    [HarmonyTranspiler]
    [HarmonyPatch(nameof(BuildTool_BlueprintPaste.DetermineReforms))]
    private static IEnumerable<CodeInstruction> DetermineReforms_Transpiler(IEnumerable<CodeInstruction> instructions,
        ILGenerator il)
    {
        // Broadcast the reform changes before ClearReformData()
        var codeInstructions = instructions as CodeInstruction[] ?? instructions.ToArray();
        var matcher = new CodeMatcher(codeInstructions, il).End()
            .MatchBack(true,
                new CodeMatch(OpCodes.Ldarg_0),
                new CodeMatch(i => i.opcode == OpCodes.Call && ((MethodInfo)i.operand).Name == "ClearReformData")
            );

        if (matcher.IsInvalid)
        {
            Log.Warn("Transpiler BuildTool_BlueprintPaste.DetermineReforms failed.");
            return codeInstructions;
        }

        // Both full and partial pastes set the final balance. Keep the actual change local to
        // this invocation and send it only when we reach the terrain broadcast below.
        var sandDelta = il.DeclareLocal(typeof(long));
        matcher.Insert(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldloc, sandDelta),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BuildTool_BlueprintPaste_Transpiler), nameof(BroadcastReform)))
        );

        var setter = AccessTools.Method(typeof(Player), nameof(Player.SetSandCount));
        var capture = AccessTools.Method(typeof(BuildTool_BlueprintPaste_Transpiler), nameof(SetBlueprintSandCount));
        return matcher.Start()
            .MatchForward(false, new CodeMatch(i => i.Calls(setter)))
            .Repeat(m => m.SetAndAdvance(OpCodes.Call, capture)
                    .InsertAndAdvance(new CodeInstruction(OpCodes.Stloc, sandDelta)),
                _ => Log.Warn("Could not find Player.SetSandCount in BuildTool_BlueprintPaste.DetermineReforms."))
            .InstructionEnumeration();
    }

    private static long SetBlueprintSandCount(Player player, long newSandCount, ESandSource source)
    {
        var previous = player.sandCount;
        player.SetSandCount(newSandCount, source);
        // Shared-soil clients wait for the host to update their balance.
        return source == ESandSource.Reform && player.sandCount == previous ? newSandCount - previous : 0;
    }

    private static void BroadcastReform(BuildTool_BlueprintPaste buildTool, long sandDelta)
    {
        if (!Multiplayer.IsActive) return;

        if (buildTool.hasPastedReform)
        {
            Multiplayer.Session.Network.SendPacketToLocalStar(new FoundationBlueprintPastePacket(
                buildTool.planet.id, buildTool.tmpModLevel, buildTool.factory.platformSystem.reformData));
        }
        else
        {
            var reformTool = buildTool.player.controller.actionBuild.reformTool;
            var brushType = (reformTool != null) ? reformTool.brushType : 0;
            var brushColor = (reformTool != null) ? reformTool.brushColor : 0;
            Multiplayer.Session.Network.SendPacketToLocalStar(new FoundationBlueprintPastePacket(
                buildTool.planet.id, buildTool.tmpModLevel, buildTool.reformGridIds.ToArray(), brushType, brushColor));
        }

        // The manual reform brush already sends a balance in Player_Patch.SetSandCount_Prefix.
        var session = Multiplayer.Session;
        if (sandDelta != 0 && session.IsClient && !session.LocalPlayer.IsHost && Config.Options.SyncSoil &&
            !session.Factories.IsIncomingRequest.Value && !session.Planets.IsIncomingRequest.Value &&
            session.Factories.PacketAuthor == NebulaModAPI.AUTHOR_NONE &&
            session.Factories.TargetPlanet == NebulaModAPI.PLANET_NONE && session.Factories.EventFactory == null &&
            buildTool.planet == GameMain.localPlanet && buildTool.factory == buildTool.planet.factory &&
            buildTool.player == GameMain.mainPlayer && buildTool.actionBuild.activeTool == buildTool &&
            !buildTool.actionBuild.reformTool.drawing)
        {
            session.Client.SendPacket(new PlayerSandCount(sandDelta, true));
        }
    }
}
