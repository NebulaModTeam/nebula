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

    // The subject of a When step acts, e.g. "client A builds ...".
    [BeforeStep]
    public async Task RecordInventories(ScenarioContext scenario, Inventories inventories)
    {
        var step = scenario.StepContext.StepInfo;
        if (step.StepDefinitionType == StepDefinitionType.When)
        {
            var actor = Regex.Match(step.Text, "^(host|client [A-Z]) ");
            await inventories.Record(actor.Success ? actor.Groups[1].Value : null);
        }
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
