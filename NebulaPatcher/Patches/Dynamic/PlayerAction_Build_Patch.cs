#region

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NebulaAPI;
using NebulaModel.Logger;
using NebulaModel.Packets.Factory;
using NebulaWorld;
using NebulaWorld.Factory;
using UnityEngine;

#endregion

namespace NebulaPatcher.Patches.Dynamic;

[HarmonyPatch(typeof(PlayerAction_Build))]
internal class PlayerAction_Build_Patch
{
    // The area tool visits a preview every frame while the button is held.
    // A client must wait for the host to remove it. Allow a retry if the request
    // was lost or rejected, and forget the ID as soon as the slot is recycled.
    private static readonly ConditionalWeakTable<PlanetFactory, Dictionary<int, (int Proto, Vector3 Pos, float Sent)>>
        Pending = new();

    private static bool AlreadyRequested(PlanetFactory factory, int objId, int protoId)
    {
        var requests = Pending.GetOrCreateValue(factory);
        var pos = objId > 0 ? factory.entityPool[objId].pos : factory.prebuildPool[-objId].pos;
        var now = Time.realtimeSinceStartup;
        if (requests.TryGetValue(objId, out var last) && last.Proto == protoId && last.Pos.Equals(pos) &&
            now - last.Sent < 3f)
        {
            return true;
        }
        requests[objId] = (protoId, pos, now);
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemoveEntityWithComponents))]
    private static void OnEntityRemoved(PlanetFactory __instance, int __0)
    {
        if (Pending.TryGetValue(__instance, out var requests))
        {
            requests.Remove(__0);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetFactory), nameof(PlanetFactory.RemovePrebuildWithComponents))]
    private static void OnPrebuildRemoved(PlanetFactory __instance, int __0)
    {
        if (Pending.TryGetValue(__instance, out var requests))
        {
            requests.Remove(-__0);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(PlayerAction_Build.DoDismantleObject))]
    public static bool DoDismantleObject_Prefix(PlayerAction_Build __instance, int objId)
    {
        if (!Multiplayer.IsActive)
        {
            return true;
        }

        var planetId = Multiplayer.Session.Factories.TargetPlanet != NebulaModAPI.PLANET_NONE
            ? Multiplayer.Session.Factories.TargetPlanet
            : __instance.planet?.id ?? -1;
        // TODO: handle if 2 clients or if host and client trigger a destruct of the same object at the same time

        // If the object is a prebuild, remove it from the prebuild request list
        if (Multiplayer.Session.LocalPlayer.IsHost && objId < 0)
        {
            if (!Multiplayer.Session.Factories.ContainsPrebuildRequest(planetId, -objId))
            {
                Log.Warn(
                    $"DestructFinally was called without having a corresponding PrebuildRequest for the prebuild {-objId} on the planet {planetId}");
                return false;
            }

            Multiplayer.Session.Factories.RemovePrebuildRequest(planetId, -objId);
        }


        if (Multiplayer.Session.LocalPlayer.IsHost || !Multiplayer.Session.Factories.IsIncomingRequest.Value)
        {
            var protoId = FactoryManager.GetObjectProtoId(__instance.factory, objId);
            if (Multiplayer.Session.IsClient && protoId > 0 && __instance.dismantleTool is { active: true, cursorType: 1 } &&
                __instance.factory == __instance.planet?.factory && __instance.factory.planetId == planetId &&
                AlreadyRequested(__instance.factory, objId, protoId))
            {
                return false;
            }

            Multiplayer.Session.Network.SendPacket(new DestructEntityRequest(planetId, objId, protoId,
                Multiplayer.Session.Factories.PacketAuthor == NebulaModAPI.AUTHOR_NONE
                    ? Multiplayer.Session.LocalPlayer.Id
                    : Multiplayer.Session.Factories.PacketAuthor));
        }

        return Multiplayer.Session.LocalPlayer.IsHost || Multiplayer.Session.Factories.IsIncomingRequest.Value;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(PlayerAction_Build.SetFactoryReferences))]
    public static bool SetFactoryReferences_Prefix()
    {
        if (!Multiplayer.IsActive)
        {
            return true;
        }

        return !Multiplayer.Session.Factories.IsIncomingRequest.Value ||
               Multiplayer.Session.Factories.PacketAuthor == Multiplayer.Session.LocalPlayer.Id ||
               Multiplayer.Session.Factories.TargetPlanet == GameMain.localPlanet?.id;
    }
}
