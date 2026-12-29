#region

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NebulaAPI;
using NebulaModel.Logger;
using NebulaWorld;
using Target = (int Proto, int Model, UnityEngine.Vector3 Pos, UnityEngine.Quaternion Rot);

#endregion

namespace NebulaPatcher.Patches.Transpilers;

[HarmonyPatch]
internal static class BuildTool_Dismantle_Transpiler
{
    private static readonly ConditionalWeakTable<MultiplayerSession, ConditionalWeakTable<PlanetFactory, Requests>>
        Pending = new();

    // Only wrap vanilla tool calls. Other callers (e.g. undo and cut) and host replays
    // also use DoDismantleObject, even when the area tool happens to be active.
    [HarmonyTranspiler]
    [HarmonyPatch(typeof(BuildTool_Dismantle), nameof(BuildTool_Dismantle.DismantleAction))]
    [HarmonyPatch(typeof(BuildTool_Dismantle), nameof(BuildTool_Dismantle.DismantleQueryConfirm))]
    private static IEnumerable<CodeInstruction> Dismantle_Transpiler(IEnumerable<CodeInstruction> instructions,
        MethodBase original)
    {
        var code = instructions.ToArray();
        var method = AccessTools.Method(typeof(PlayerAction_Build), nameof(PlayerAction_Build.DoDismantleObject));
        var calls = code.Where(i => i.Calls(method)).ToArray();
        var expected = original.Name == nameof(BuildTool_Dismantle.DismantleAction) ? 2 : 1;
        if (calls.Length != expected)
        {
            Log.Warn($"Unexpected DoDismantleObject calls in {original.Name}. Skipping duplicate request check.");
            return code;
        }
        var wrapper = AccessTools.Method(typeof(BuildTool_Dismantle_Transpiler), nameof(DismantleFromTool));
        foreach (var call in calls)
        {
            call.opcode = OpCodes.Call;
            call.operand = wrapper;
        }
        return code;
    }

    private static bool DismantleFromTool(PlayerAction_Build action, int objId)
    {
        var session = Multiplayer.Session;
        var factory = action.factory;
        if (session is not { IsClient: true, IsGameLoaded: true, LocalPlayer.IsHost: false } ||
            session.Factories is not { IsIncomingRequest.Value: false, TargetPlanet: NebulaModAPI.PLANET_NONE } ||
            factory == null || factory != action.planet?.factory || factory.planetId != action.planet.id)
        {
            return action.DoDismantleObject(objId);
        }

        var target = GetTarget(factory, objId);
        if (target.Proto <= 0)
        {
            return action.DoDismantleObject(objId);
        }

        var requests = Pending.GetOrCreateValue(session).GetOrCreateValue(factory);
        var now = Stopwatch.GetTimestamp();
        if (requests.IsPending(objId, target, now))
        {
            return false;
        }

        // Nebula returns false on a client after sending the request. A synchronous
        // removal or an exception must not leave a pending entry.
        var removed = action.DoDismantleObject(objId);
        if (!removed && GetTarget(factory, objId).Equals(target))
        {
            requests.Remember(objId, target, now);
        }
        return removed;
    }

    private static Target GetTarget(PlanetFactory factory, int objId)
    {
        if (objId > 0 && factory.entityPool is { } entities && objId < entities.Length && entities[objId].id == objId)
        {
            ref var entity = ref entities[objId];
            return (entity.protoId, entity.modelIndex, entity.pos, entity.rot);
        }
        if (objId is < 0 and > int.MinValue && factory.prebuildPool is { } plans &&
            -objId < plans.Length && plans[-objId].id == -objId)
        {
            ref var plan = ref plans[-objId];
            return (plan.protoId, plan.modelIndex, plan.pos, plan.rot);
        }
        return default;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemoveEntityWithComponents))]
    private static void OnEntityRemoved(PlanetFactory __instance, int __0) => Forget(__instance, __0);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemovePrebuildWithComponents))]
    private static void OnPrebuildRemoved(PlanetFactory __instance, int __0) => Forget(__instance, -__0);

    private static void Forget(PlanetFactory factory, int objId)
    {
        // The same slot can be rebuilt with identical proto, model and transform.
        if (Multiplayer.Session is { } session && Pending.TryGetValue(session, out var factories) &&
            factories.TryGetValue(factory, out var requests))
        {
            requests.ById.Remove(objId);
        }
    }

    private sealed class Requests
    {
        private const int Limit = 8192;
        private static readonly long RetryDelay = 3 * Stopwatch.Frequency;
        internal readonly Dictionary<int, (Target Target, long Sent)> ById = new();
        private long nextSweep;

        internal bool IsPending(int id, Target target, long now) =>
            ById.TryGetValue(id, out var prior) && now >= prior.Sent && now - prior.Sent < RetryDelay &&
            prior.Target.Equals(target);

        internal void Remember(int id, Target target, long now)
        {
            // Rejected requests have no acknowledgement. Bound their cost and
            // let new requests through even when there is no space to track them.
            if (ById.Count >= Limit && now >= nextSweep)
            {
                nextSweep = now + Stopwatch.Frequency;
                foreach (var key in ById.Where(p => now - p.Value.Sent >= RetryDelay).Select(p => p.Key).ToArray())
                {
                    ById.Remove(key);
                }
            }
            if (ById.Count < Limit || ById.ContainsKey(id))
            {
                ById[id] = (target, now);
            }
        }
    }
}
