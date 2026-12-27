using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

[Binding]
public class ScreenshotSteps(Game game)
{
    private static readonly TimeSpan saveTimeout = TimeSpan.FromSeconds(30);

    // One file per peer in its BepInEx/screenshots folder; the paths are printed.
    [When("^every peer takes a screenshot named \"(.+)\"$")]
    public async Task WhenEveryPeerTakesAScreenshot(string name)
    {
        foreach (var peer in game.Peers)
        {
            var path = await peer.Send(new TakeScreenshot { Name = name });
            var until = DateTime.UtcNow + saveTimeout;
            while (!await peer.Send(new ScreenshotSaved { Path = path }))
            {
                Assert.IsLessThan(until, DateTime.UtcNow, $"{peer.Name} did not save {path}");
                await Task.Delay(200);
            }
            Console.WriteLine($"{peer.Name} screenshot {path}");
        }
    }
}
