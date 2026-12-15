#region

using System;
using HarmonyLib;
using NebulaScenarios.Contracts;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Flies the local player to a place with a player's controls: jump twice and climb to take off, forward and boost
// toward the aim, brake near the end, the warp key between stars. At a planet it lands where fast travel does, a spot
// on land: into the ground, a move order (the right click) to the spot, down. The game moves the mecha, switches
// between walking, flying and sailing, and enters stars and planets as in any flight.
[HarmonyPatch]
public static class Pilot
{
    // Farther than this it warps, as the game's own navigation does.
    private const double WarpMeters = 80000;
    // Leaves a planet's range this far above the ground before it aims at the target, so the planet is not in the way.
    private const double ClearMeters = 1000;
    // A point in space is reached this close, once slower than StopSpeed; in a star's range its gravity keeps a braking
    // ship falling, slower than DriftSpeed.
    private const double ArriveMeters = 1000;
    private const double StopSpeed = 0.01;
    private const double DriftSpeed = 1;
    // Holding forward sails at least this fast; faster only if far enough to brake in BrakeSeconds.
    private const double CruiseSpeed = 100;
    private const double BrakeSeconds = 4;
    // Between two presses of the warp key, so that one does not end the warp the other started.
    private const float WarpKeyPause = 3;
    // Sails at the spot only this far above the plane of its horizon, so not through the planet or its hills.
    private const double HorizonMeters = 50;
    // Lands this close to the spot; farther than FlyMeters on the ground it flies there.
    private const float LandMeters = 10;
    private const float FlyMeters = 200;

    private static PlanetData planet;
    private static Func<VectorLF3> point;
    private static float lastWarpKey = float.MinValue;

    // What the flight does now, null when none is under way.
    public static string Stage { get; private set; }

    // The boost key, held by the pilot.
    public static bool Boost { get; private set; }

    // Returns the planet it flies to, 0 for a point in space.
    public static int Fly(Place place)
    {
        if (GameMain.mainPlayer.mecha.thrusterLevel < 2)
        {
            throw new InvalidOperationException("the mecha cannot sail; unlock its thrusters first");
        }
        var target = Travel.Planet(place);
        planet = target;
        if (target != null)
        {
            point = () => Spot(target);
        }
        else
        {
            // Where it is now: the planet of the orbit moves on.
            var fixedPoint = place == Place.Orbit ? Travel.Orbit() : Travel.DeepSpace();
            point = () => fixedPoint;
        }
        Stage = "start";
        return target?.id ?? 0;
    }

    // A flight does not outlive its game.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameMain), nameof(GameMain.Begin))]
    public static void Begin_Postfix()
    {
        Done();
    }

    // After the game read the keys, as if the player pressed these.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerController), "GetInput")]
    public static void GetInput_Postfix(PlayerController __instance)
    {
        if (Stage == null || VFInput.inFullscreenGUI || __instance.gameData.disableController || !__instance.player.isAlive ||
            UIGame.viewMode >= EViewMode.Globe)
        {
            return;
        }
        var player = __instance.player;
        var onTarget = planet != null && GameMain.localPlanet == planet;
        // On the ground from the spot
        var away = onTarget ? Vector3.Distance(player.position.normalized, planet.birthPoint.normalized) * planet.realRadius : 0;
        switch (player.movementState)
        {
            case EMovementState.Walk when onTarget && away <= LandMeters && player.currentOrder is null or { targetReached: true }:
                Done();
                break;
            // Drift is on water, which the spot is not.
            case EMovementState.Walk or EMovementState.Drift when onTarget && away <= FlyMeters:
                Stage = "walk";
                if (away > LandMeters)
                {
                    MoveTo(player, planet.birthPoint);
                }
                break;
            case EMovementState.Walk or EMovementState.Drift:
                // The first press jumps; the next, while in the air, starts flying.
                Stage = "take-off";
                __instance.input0.z = 1;
                break;
            case EMovementState.Fly when onTarget && away > LandMeters:
                Stage = "approach";
                MoveTo(player, planet.birthPoint);
                break;
            case EMovementState.Fly when onTarget:
                Stage = "landing";
                __instance.input1.y = -1;
                break;
            case EMovementState.Fly:
                // Up, and forward for the speed sailing needs
                Stage = "climb";
                __instance.input1.y = 1;
                __instance.input0.y = 1;
                break;
            default:
                Sail(__instance, player);
                break;
        }
    }

    private static void Sail(PlayerController controller, Player player)
    {
        var to = point() - player.uPosition;
        var distance = to.magnitude;
        var speed = controller.actionSail.visual_uvel.magnitude;
        controller.fwdRayUDir = Aim(player, to);
        if (planet == null && distance < ArriveMeters && !player.warping)
        {
            Stage = "stop";
            Boost = false;
            controller.input0.y = -1;
            if (speed < (controller.universalGravity.magnitude > 0 ? DriftSpeed : StopSpeed))
            {
                Done();
            }
            return;
        }
        if (player.warping)
        {
            // Near a planet in its way the game ends the warp; a point in space has none, so end it in time.
            if (planet == null && distance < Math.Max(WarpMeters, speed * 3))
            {
                PressWarp();
            }
        }
        else if (distance > WarpMeters && player.mecha.thrusterLevel >= 3 && GameMain.localPlanet == null &&
                 VectorLF3.AngleDEG(player.uVelocity, to) < 10)
        {
            PressWarp();
        }
        var wanted = Math.Max(CruiseSpeed, distance / BrakeSeconds);
        if (!player.warping && speed > wanted * 1.2)
        {
            Stage = "brake";
            Boost = false;
            controller.input0.y = -1;
            return;
        }
        Stage = player.warping ? "warp" : "sail";
        Boost = !player.warping && speed < wanted;
        controller.input0.y = 1;
    }

    // Straight at the target, unless a planet is in the way: away from one it leaves, around the target to its spot.
    private static VectorLF3 Aim(Player player, VectorLF3 to)
    {
        var near = GameMain.localPlanet;
        if (near == null)
        {
            return to.normalized;
        }
        var up = (player.uPosition - near.uPosition).normalized;
        if (near == planet)
        {
            var spot = point();
            if (VectorLF3.Dot(player.uPosition - spot, (spot - near.uPosition).normalized) > HorizonMeters)
            {
                return to.normalized;
            }
        }
        else if ((player.uPosition - near.uPosition).magnitude > near.realRadius + ClearMeters)
        {
            return to.normalized;
        }
        // Up and sideways toward the target, so a target behind the planet is not straight through it.
        var side = to - up * VectorLF3.Dot(to, up);
        if (side.magnitude < 1)
        {
            side = VectorLF3.Cross(up, new VectorLF3(0, 1, 0));
        }
        return (up + side.normalized).normalized;
    }

    // Where fast travel lands, picked by the game on land once the planet is loaded; until then the nearest ground.
    private static VectorLF3 Spot(PlanetData target)
    {
        if (target.birthPoint.sqrMagnitude > 1)
        {
            return target.uPosition + (VectorLF3)(target.runtimeRotation * target.birthPoint);
        }
        return target.uPosition + (GameMain.mainPlayer.uPosition - target.uPosition).normalized * target.realRadius;
    }

    // The right click on the ground: the mecha walks or flies there.
    private static void MoveTo(Player player, Vector3 spot)
    {
        var order = player.currentOrder;
        if (order == null || order.targetReached || order.target != spot)
        {
            player.Order(OrderNode.MoveTo(spot), false);
        }
    }

    private static void PressWarp()
    {
        if (Time.time - lastWarpKey < WarpKeyPause)
        {
            return;
        }
        lastWarpKey = Time.time;
        Travel.PressWarp();
    }

    private static void Done()
    {
        Stage = null;
        Boost = false;
        planet = null;
        point = null;
    }
}
