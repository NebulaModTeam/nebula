#region

using HarmonyLib;
using NebulaModel.Networking;
using NebulaModel.Packets.Trash;
using NebulaWorld;

#endregion

namespace NebulaPatcher.Patches.Dynamic;

[HarmonyPatch(typeof(UILootFilter))]
public class UILootFilter_Patch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(UILootFilter.ApplyFilterSettings))]
    public static void ApplyFilterSettings_Postfix()
    {
        if (!Multiplayer.IsActive) return;

        using var writer = new BinaryUtils.Writer();
        writer.BinaryWriter.Write(GameMain.data.trashSystem.globalEnemyDropBans.Count);
        foreach (var itemId in GameMain.data.trashSystem.globalEnemyDropBans)
        {
            writer.BinaryWriter.Write(itemId);
        }
        writer.BinaryWriter.Write(GameMain.data.trashSystem.customEnemyDropSettings.Count);
        foreach (var setting in GameMain.data.trashSystem.customEnemyDropSettings)
        {
            writer.BinaryWriter.Write(setting.Key);
            writer.BinaryWriter.Write(setting.Value);
        }
        Multiplayer.Session.Network.SendPacket(new TrashSystemLootFilterPacket(writer.CloseAndGetBytes()));
    }
}
