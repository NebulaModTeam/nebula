using HarmonyLib;
using NebulaModel.Packets.GameHistory;
using NebulaWorld;

namespace NebulaPatcher.Patches.Dynamic;

[HarmonyPatch(typeof(DoodadManager))]
internal class DoodadManager_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(DoodadManager.TryCollectDecoration))]
    private static void TryCollectDecoration_Postfix(DoodadData doodad, bool __result)
    {
        if (!__result || !Multiplayer.IsActive)
        {
            return;
        }

        SendDoodadState(doodad);
    }

    [HarmonyPostfix]
    [HarmonyPatch("RegisterDoodadObjFounded")]
    private static void RegisterDoodadObjFounded_Postfix(DoodadData doodad)
    {
        if (!Multiplayer.IsActive)
        {
            return;
        }

        SendDoodadState(doodad);
    }

    private static void SendDoodadState(DoodadData doodad)
    {
        var key = DoodadManager.GetObjKey(doodad);
        if (key == 0)
        {
            return;
        }

        Multiplayer.Session.Network.SendPacket(new DoodadStatePacket(
            key, doodad.protoId, doodad.decorationReadyTick));
    }
}
