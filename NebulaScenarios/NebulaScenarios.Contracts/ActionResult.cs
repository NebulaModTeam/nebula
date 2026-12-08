namespace NebulaScenarios.Contracts;

public enum Outcome
{
    Done,
    // Refused by the game, as it would refuse a player
    Rejected,
    // The action's target does not exist
    Missing
}

// What came of a player action.
public class ActionResult
{
    public Outcome Outcome { get; set; }
    public string Reason { get; set; }

    public static ActionResult Of(Outcome outcome, string reason = null)
    {
        return new ActionResult { Outcome = outcome, Reason = reason };
    }
}
