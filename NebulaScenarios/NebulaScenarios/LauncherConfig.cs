using System.Reflection;
using Newtonsoft.Json;

namespace NebulaScenarios;

// launcher.json, see launcher.example.json.
public class LauncherConfig
{
    // NebulaScenarios/scripts, set by the build
    public static readonly string ScriptsDir = typeof(LauncherConfig).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ScriptsDir").Value!;

    public string[] Start { get; set; } = [];
    public string[] Stop { get; set; } = [];
    public int AgentPort { get; set; } = 8601;
    public ushort HostPort { get; set; } = 8611;
    public bool KeepRunning { get; set; }

    public static LauncherConfig Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "launcher.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Copy NebulaScenarios/launcher.example.json to NebulaScenarios/launcher.json, which the build copies here", path);
        }
        return Parse(File.ReadAllText(path), path);
    }

    // {scripts} in start and stop becomes ScriptsDir; source names the JSON in errors.
    public static LauncherConfig Parse(string json, string source)
    {
        LauncherConfig config;
        try
        {
            config = JsonConvert.DeserializeObject<LauncherConfig>(json)!;
        }
        catch (JsonReaderException e)
        {
            throw new InvalidDataException(
                $"{source} is not valid JSON: {e.Message} JSON writes a backslash as \\\\, so write a Windows path as C:\\\\DSP or C:/DSP.", e);
        }
        config.Start = [.. config.Start.Select(arg => arg.Replace("{scripts}", ScriptsDir))];
        config.Stop = [.. config.Stop.Select(arg => arg.Replace("{scripts}", ScriptsDir))];
        return config;
    }
}
