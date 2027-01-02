#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using NebulaModel;
using NebulaModel.Logger;
using NebulaWorld;
using NebulaWorld.Planet;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

#endregion

namespace NebulaPatcher.Patches.Misc;

// Collections of patches that need to make game run in nographics mode
// This part only get patch when Multiplayer.IsDedicated is true
internal class Dedicated_Server_Patches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameMain), nameof(GameMain.Begin))]
    public static void GameMainBegin_Postfix()
    {
        if (!Multiplayer.IsActive)
        {
            return;
        }
        Log.Info($">> RemoteAccessEnabled: {Config.Options.RemoteAccessEnabled}");
        Log.Info(">> RemoteAccessPassword: " +
                 (string.IsNullOrWhiteSpace(Config.Options.RemoteAccessPassword) ? "None" : "Protected"));
        Log.Info($">> AutoPauseEnabled: {Config.Options.AutoPauseEnabled}");
        if (Config.Options.AutoPauseEnabled)
        {
            GameMain.Pause();
        }

        if (GameMain.mainPlayer != null)
        {
            // Don't let the player of dedicated server to interact with enemies
            GameMain.mainPlayer.isAlive = false;
            // Don't let the player of dedicated server send out construction drones 
            GameMain.mainPlayer.mecha.constructionModule.droneEnabled = false;
        }
    }

    // Stop game rendering
    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameLogic), nameof(GameLogic.Draw))]
    [HarmonyPatch(typeof(GameLogic), nameof(GameLogic.DrawPost))]
    [HarmonyPatch(typeof(FactoryModel), nameof(FactoryModel.LateUpdate))]
    [HarmonyPatch(typeof(SectorModel), nameof(SectorModel.LateUpdate))]
    public static bool OnDraw_Prefix()
    {
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameMain), nameof(GameMain.LateUpdate))]
    public static bool OnLateUpdate()
    {
        // Because UIRoot._LateUpdate() doesn't run in headless mode, we need this to enable autosave
        UIRoot.instance.uiGame.autoSave._LateUpdate();
        return false;
    }

    // Destroy gameObject so Update() won't execute
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlanetAtmoBlur), nameof(PlanetAtmoBlur.Start))]
    public static bool PlanetAtmoBlur_Start(PlanetAtmoBlur __instance)
    {
        Object.Destroy(__instance.gameObject);
        return false;
    }

    // RenderTexture is not support, so disable all functions using the constructor
    [HarmonyPrefix]
    [HarmonyPatch(typeof(DysonMapCamera), nameof(DysonMapCamera.CheckOrCreateRTex))]
    [HarmonyPatch(typeof(GameCamera), nameof(GameCamera.CaptureScreenshot))] // Save won't have a img preview when disable
    [HarmonyPatch(typeof(GameCamera), nameof(GameCamera.CaptureScreenShot))]
    [HarmonyPatch(typeof(MechaEditorCamera), nameof(MechaEditorCamera.CheckOrCreateRTex))]
    [HarmonyPatch(typeof(UIDysonOrbitPreview), nameof(UIDysonOrbitPreview.CheckOrCreateRTex))]
    [HarmonyPatch(typeof(UIMechaMaterialBall), nameof(UIMechaMaterialBall._OnCreate))]
    [HarmonyPatch(typeof(UIMechaSaveGroup), nameof(UIMechaSaveGroup._OnCreate))]
    [HarmonyPatch(typeof(UIMilkyWay), nameof(UIMilkyWay.CheckOrCreateRTex))]
    [HarmonyPatch(typeof(UIMinimap3DControl), nameof(UIMinimap3DControl._OnCreate))]
    // _OnDestroy unconditionally releases the render texture skipped by _OnCreate.
    [HarmonyPatch(typeof(UIMinimap3DControl), nameof(UIMinimap3DControl._OnDestroy))]
    [HarmonyPatch(typeof(UISplitterWindow), nameof(UISplitterWindow._OnCreate))]
    [HarmonyPatch(typeof(UIStarmap), nameof(UIMilkyWay.CheckOrCreateRTex))]
    [HarmonyPatch(typeof(TranslucentImageSource), nameof(TranslucentImageSource.CreateNewBlurredScreen))]
    private static bool RenderTexture_Prefix()
    {
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ComputeShader), nameof(ComputeShader.FindKernel))]
    [HarmonyPatch(typeof(ComputeShader), nameof(ComputeShader.GetKernelThreadGroupSizes))]
    [HarmonyPatch(typeof(ComputeShader), nameof(ComputeShader.Dispatch))]
    public static bool ComputeShader_Prefix()
    {
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ComputeBuffer), nameof(ComputeBuffer.SetData), typeof(Array))]
    [HarmonyPatch(typeof(ComputeBuffer), nameof(ComputeBuffer.GetData), typeof(Array), typeof(int), typeof(int),
        typeof(int))] //DysonSwarm.Export
    public static bool ComputeBuffer_Prefix()
    {
        return false;
    }

    [HarmonyTranspiler]
    [HarmonyPatch(typeof(DysonSwarm), nameof(DysonSwarm.GameTick))]
    private static IEnumerable<CodeInstruction> DysonSwarmGameTick_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        // Remove first part of the functions about computeShader
        // (this.computeShader.Set..., this.Dispatch_UpdateVel, this.Dispatch_UpdatePos)
        var codeInstructions = instructions as CodeInstruction[] ?? instructions.ToArray();
        try
        {
            var matcher = new CodeMatcher(codeInstructions)
                .MatchForward(false,
                    new CodeMatch(OpCodes.Call, AccessTools.Method(typeof(DysonSwarm), nameof(DysonSwarm.Dispatch_UpdatePos))));
            var num = matcher.Pos + 1;
            matcher.Start()
                .RemoveInstructions(num);
            return matcher.InstructionEnumeration();
        }
        catch
        {
            Log.Error("DysonSwarmGameTick_Transpiler failed. Mod version not compatible with game version.");
            return codeInstructions;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(DysonSwarm), nameof(DysonSwarm.SetSailCapacity))]
    public static void DysonSwarmSetSailCapacity_Prefix(DysonSwarm __instance)
    {
        // Skip the part of computeShader in if (this.swarmBuffer != null)
        // (this.computeShader.SetBuffer(...), this.Dispatch_BlitBuffer())
        if (__instance.swarmBuffer == null)
        {
            return;
        }
        __instance.swarmBuffer.Release();
        __instance.swarmInfoBuffer.Release();
        __instance.swarmBuffer = null;
        __instance.swarmInfoBuffer = null;
    }


    // From user report
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Graphic), nameof(Graphic.DoMeshGeneration))]
    [HarmonyPatch(typeof(Graphic), nameof(Graphic.DoLegacyMeshGeneration))]
    public static bool DoMeshGeneration_Prefix()
    {
        return false;
    }

    // Fixes a UI Object reference not set error during headless load due to there being no UI enabled.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(UICommunicatorIndicator), nameof(UICommunicatorIndicator._OnLateUpdate))]
    public static bool UICommunicatorIndicatorOnLateUpdate_Prefix()
    {
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlanetATField), nameof(PlanetATField.RecalculatePhysicsShape))]
    public static bool RecalculatePhysicsShape_Prefix(PlanetATField __instance)
    {
        // The game shapes the shield with a compute shader, which a server without a graphics card can't run.
        // This does what the original method does, with the shader replaced by the same math on the CPU (ShieldShape).
        if (__instance.generatorCount > 0)
        {
            __instance.CreatePhysics();
            var vertices = __instance.physicsMeshVertsOriginal;
            // With -nographics the shader isn't loaded, so the material has no _K and reads as 0. 2.1 is the value it has in the game files.
            var material = __instance.displayMaterial;
            var blend = material.HasProperty("_K") ? material.GetFloat("_K") : 2.1f;
            ShieldShape.Calculate(vertices, __instance.generatorMatrix, __instance.generatorCount, __instance.planet.realRadius,
                60.8f, blend, 0.05f, __instance.physicsMeshVerts, __instance.physicsMeshNorms,
                out var coverage, out var protection);
            __instance.physicsArgs[0] = coverage;
            __instance.physicsArgs[1] = protection;

            if (coverage > 0 && __instance.isEmpty)
            {
                __instance.rigidTime = 600;
            }
            __instance.isEmpty = coverage == 0;
            __instance.isSpherical = coverage >= (long)vertices.Length * 1000;
            __instance.energyMaxTarget = (long)(1200000000000.0 * (coverage / (vertices.Length * 1000.0)) + 0.5);

            // These are used in raycasting tests to see if a relay would hit a shield
            if (__instance.isEmpty || __instance.isSpherical || __instance.colliderHotTicks <= 0)
            {
                __instance.CloseColliderObject();
            }
            else
            {
                __instance.OpenColliderObject();
            }
            if (__instance.physicsMeshCollider != null)
            {
                __instance.physicsMeshCollider.sharedMesh = null;
            }
            if (!__instance.isEmpty)
            {
                __instance.physicsMesh.vertices = __instance.physicsMeshVerts;
                __instance.physicsMesh.normals = __instance.physicsMeshNorms;
            }
            if (__instance.physicsMeshCollider != null)
            {
                __instance.physicsMeshCollider.sharedMesh = __instance.physicsMesh;
            }
        }
        else
        {
            __instance.ClearPhysics();
            __instance.energyMaxTarget = 0L;
        }

        // The game compares with these to see if the generators changed, also when the last one is gone
        __instance.generatorCountPresent = __instance.generatorCount;
        if (__instance.generatorMatrix != null)
        {
            Array.Copy(__instance.generatorMatrix, __instance.generatorMatrixPresent, __instance.generatorMatrix.Length);
        }
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlanetATField), nameof(PlanetATField.TestRelayCondition))]
    public static void StopLanding(PlanetATField __instance, ref bool __result)
    {
        // Balance: Stop relay landing when there are 7 or more working shield generators
        __result &= !(__instance.energy > 0 && __instance.generatorCount >= 7);
    }
}
