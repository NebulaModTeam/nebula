#region

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NebulaAPI;
using NebulaWorld;
using UpgradeTarget = (int ProtoId, int ModelIndex, UnityEngine.Vector3 Position, UnityEngine.Quaternion Rotation);

#endregion

namespace NebulaPatcher.Patches.Dynamic;

[HarmonyPatch]
internal class BuildTool_Upgrade_Patch
{
    private const int MAX_PENDING = 8192;
    private static readonly ConditionalWeakTable<MultiplayerSession, PendingUpgrades> Pending = new();

    // The tool clears once_upgrades on mouse release. A second click can exchange
    // items again before the host updates the building. Wrap only the tool's calls,
    // leaving click placement, blueprint replay and other callers untouched.
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(BuildTool_Upgrade), nameof(BuildTool_Upgrade.UpgradeAction))]
    private static IEnumerable<CodeInstruction> UpgradeAction_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return instructions.MethodReplacer(
            AccessTools.Method(typeof(PlayerAction_Build), nameof(PlayerAction_Build.DoUpgradeObject)),
            AccessTools.Method(typeof(BuildTool_Upgrade_Patch), nameof(TryUpgrade)));
    }

    private static bool TryUpgrade(PlayerAction_Build action, int objId, int grade, int upgrade, out int error)
    {
        var session = Multiplayer.Session;
        var factory = action.factory;
        if (session?.IsClient != true || !session.IsGameLoaded || session.LocalPlayer?.IsHost != false ||
            session.Factories?.TargetPlanet != NebulaModAPI.PLANET_NONE || session.Factories.IsIncomingRequest.Value ||
            factory == null || action.planet?.factory != factory)
        {
            return action.DoUpgradeObject(objId, grade, upgrade, out error);
        }

        var target = GetTarget(factory, objId);
        var pending = Pending.GetOrCreateValue(session);
        var now = Stopwatch.GetTimestamp();
        pending.RemoveExpired(now);
        var key = (factory, objId);
        if (pending.Requests.TryGetValue(key, out var previous))
        {
            if (now < previous.ExpiresAt && previous.Target.Equals(target))
            {
                error = 0;
                return false;
            }
            pending.Requests.Remove(key);
        }

        var sent = action.DoUpgradeObject(objId, grade, upgrade, out error);
        if (sent && target.ProtoId > 0 && action.factory == factory && target.Equals(GetTarget(factory, objId)) &&
            pending.Requests.Count < MAX_PENDING)
        {
            // Rejected requests have no object-specific acknowledgement. Allow a retry after a timeout.
            pending.Requests[key] = (target, now + 3 * Stopwatch.Frequency);
        }
        return sent;
    }

    private static UpgradeTarget GetTarget(PlanetFactory factory, int objId)
    {
        if (objId > 0 && objId < factory.entityCursor && objId < factory.entityPool?.Length)
        {
            ref var entity = ref factory.entityPool[objId];
            return entity.id == objId ? (entity.protoId, entity.modelIndex, entity.pos, entity.rot) : default;
        }
        if (objId < 0 && objId > -factory.prebuildCursor && -objId < factory.prebuildPool?.Length)
        {
            ref var prebuild = ref factory.prebuildPool[-objId];
            return prebuild.id == -objId ? (prebuild.protoId, prebuild.modelIndex, prebuild.pos, prebuild.rot) : default;
        }
        return default;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.UpgradeFinally))]
    private static void UpgradeFinally_Postfix(PlanetFactory __instance, int objId)
    {
        var session = Multiplayer.Session;
        if (session != null && Pending.TryGetValue(session, out var pending) &&
            pending.Requests.TryGetValue((__instance, objId), out var request) &&
            !request.Target.Equals(GetTarget(__instance, objId)))
        {
            pending.Requests.Remove((__instance, objId));
        }
    }

    // A replacement can reuse both the ID and the exact same model and pose.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemoveEntityWithComponents))]
    private static void RemoveEntityWithComponents_Postfix(PlanetFactory __instance, int id)
    {
        Forget(__instance, id);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemovePrebuildWithComponents))]
    private static void RemovePrebuildWithComponents_Postfix(PlanetFactory __instance, int id)
    {
        Forget(__instance, -id);
    }

    private static void Forget(PlanetFactory factory, int objId)
    {
        var session = Multiplayer.Session;
        if (session != null && Pending.TryGetValue(session, out var pending))
        {
            pending.Requests.Remove((factory, objId));
        }
    }

    private sealed class PendingUpgrades
    {
        public readonly Dictionary<(PlanetFactory Factory, int ObjId), (UpgradeTarget Target, long ExpiresAt)> Requests = new();
        private long nextSweep;

        public void RemoveExpired(long now)
        {
            if (now < nextSweep)
            {
                return;
            }
            nextSweep = now + Stopwatch.Frequency;
            foreach (var key in Requests.Where(p => p.Value.ExpiresAt <= now).Select(p => p.Key).ToArray())
            {
                Requests.Remove(key);
            }
        }
    }
}
