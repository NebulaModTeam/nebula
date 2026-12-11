#region

using System;
using System.Collections.Concurrent;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using NebulaAPI;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Drives one game instance for the scenario runner in NebulaScenarios/.
// Inert unless the game was started with -scenario-agent PORT -scenario-name NAME.
[BepInPlugin(PluginId, "NebulaScenarioAgent", "0.1.0")]
[BepInDependency("dsp.nebula-multiplayer")]
public class ScenarioAgent : BaseUnityPlugin
{
    private const string PluginId = "dsp.nebula-multiplayer.scenario-agent";

    private static readonly ConcurrentQueue<Action> mainThreadQueue = new();
    private ControlServer controlServer;

    public static string InstanceName { get; private set; }
    public static ManualLogSource Log { get; private set; }
    public static ErrorLog Errors { get; } = new();

    private void Awake()
    {
        Log = Logger;
        if (!int.TryParse(GetArg("-scenario-agent"), out var port))
        {
            Logger.LogInfo("No -scenario-agent PORT given, staying inactive");
            enabled = false;
            return;
        }
        InstanceName = GetArg("-scenario-name") ?? $"agent{port}";
        NebulaModel.Config.Options.Nickname = InstanceName;
        BepInEx.Logging.Logger.Listeners.Add(Errors);
        Harmony.CreateAndPatchAll(typeof(ScenarioAgent).Assembly, PluginId);
        NebulaModAPI.RegisterPackets(typeof(ScenarioAgent).Assembly);
        Chat.Record();

        // Peers that lose focus must keep simulating.
        Application.runInBackground = true;
        controlServer = new ControlServer(port, new CommandHandler());
        Logger.LogInfo($"Scenario agent {InstanceName} on port {port}");
    }

    private void Update()
    {
        // One per frame, as a player acts: the game's update and late update run between two commands.
        if (mainThreadQueue.TryDequeue(out var action))
        {
            action();
        }
    }

    private void OnDestroy()
    {
        controlServer?.Dispose();
    }

    public static void RunOnMainThread(Action action)
    {
        mainThreadQueue.Enqueue(action);
    }

    private static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
