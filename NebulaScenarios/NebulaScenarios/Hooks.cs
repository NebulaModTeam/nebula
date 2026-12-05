using System.Text.RegularExpressions;
using Reqnroll;
using Reqnroll.Bindings;
using Reqnroll.BoDi;

namespace NebulaScenarios;

[Binding]
public class Hooks(IObjectContainer container)
{
    private static Cluster? cluster;

    [BeforeScenario(Order = 0)]
    public void RegisterCluster()
    {
        container.RegisterInstanceAs(cluster ??= new Cluster(LauncherConfig.Load()));
    }

    private bool inWhen;

    // Before the first step of each When block; its subject acts, e.g. "client A builds ...".
    [BeforeStep]
    public async Task RecordInventories(ScenarioContext scenario, Inventories inventories)
    {
        var step = scenario.StepContext.StepInfo;
        var when = step.StepDefinitionType == StepDefinitionType.When;
        if (when && !inWhen)
        {
            var actor = Regex.Match(step.Text, "^(host|client [A-Z]) ");
            await inventories.Record(actor.Success ? actor.Groups[1].Value : null);
        }
        inWhen = when;
    }

    [AfterTestRun]
    public static async Task StopCluster()
    {
        if (cluster != null)
        {
            await cluster.DisposeAsync();
        }
    }
}
