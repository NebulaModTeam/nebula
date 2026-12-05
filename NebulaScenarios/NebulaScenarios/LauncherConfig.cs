using Newtonsoft.Json;

namespace NebulaScenarios;

// launcher.json, see launcher.example.json.
public class LauncherConfig
{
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
            throw new FileNotFoundException("Copy NebulaScenarios/launcher.example.json to launcher.json and adapt it", path);
        }
        return JsonConvert.DeserializeObject<LauncherConfig>(File.ReadAllText(path))!;
    }
}
