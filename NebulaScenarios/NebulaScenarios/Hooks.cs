using Reqnroll;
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

    [AfterTestRun]
    public static async Task StopCluster()
    {
        if (cluster != null)
        {
            await cluster.DisposeAsync();
        }
    }
}
