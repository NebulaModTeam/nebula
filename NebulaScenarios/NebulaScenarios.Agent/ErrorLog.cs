#region

using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

#endregion

namespace NebulaScenarios.Agent;

// Collects errors of all log sources, Unity's log and uncaught exceptions included.
public class ErrorLog : ILogListener
{
    private readonly List<string> errors = [];

    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        if ((eventArgs.Level & (LogLevel.Error | LogLevel.Fatal)) == 0)
        {
            return;
        }
        lock (errors)
        {
            errors.Add($"[{eventArgs.Level}:{eventArgs.Source.SourceName}] {eventArgs.Data}");
        }
    }

    public List<string> Take()
    {
        lock (errors)
        {
            var taken = errors.ToList();
            errors.Clear();
            return taken;
        }
    }

    public void Dispose()
    {
    }
}
