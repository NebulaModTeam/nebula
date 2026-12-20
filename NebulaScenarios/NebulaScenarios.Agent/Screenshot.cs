#region

using System.IO;
using BepInEx;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

public static class Screenshot
{
    public static string Take(string name, int scale)
    {
        var path = Path.Combine(Paths.BepInExRootPath, "screenshots", $"{ScenarioAgent.InstanceName}-{name}.png");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        ScreenCapture.CaptureScreenshot(path, scale);
        return path;
    }

    // Unity writes the file in one go at the end of the frame.
    public static bool Saved(string path)
    {
        return File.Exists(path) && new FileInfo(path).Length > 0;
    }
}
