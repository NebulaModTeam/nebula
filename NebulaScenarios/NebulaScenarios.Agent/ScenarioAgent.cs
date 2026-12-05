#region

using System;
using BepInEx;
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

    public static string InstanceName { get; private set; }

    private void Awake()
    {
        if (!int.TryParse(GetArg("-scenario-agent"), out var port))
        {
            Logger.LogInfo("No -scenario-agent PORT given, staying inactive");
            enabled = false;
            return;
        }
        InstanceName = GetArg("-scenario-name") ?? $"agent{port}";

        // Peers that lose focus must keep simulating.
        Application.runInBackground = true;
        Screen.SetResolution(960, 540, FullScreenMode.Windowed);
        Logger.LogInfo($"Scenario agent {InstanceName} on port {port}");
    }

    private static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
