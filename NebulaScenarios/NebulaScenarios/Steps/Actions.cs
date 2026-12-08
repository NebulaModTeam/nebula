using NebulaScenarios.Contracts;

namespace NebulaScenarios.Steps;

public static class Actions
{
    // Sends a player action and fails the step unless the game did it.
    public static async Task Do(this Instance instance, Command<ActionResult> action, string what)
    {
        var result = await instance.Send(action);
        Assert.AreEqual(Outcome.Done, result.Outcome, $"{what}: {result.Reason}");
    }
}
