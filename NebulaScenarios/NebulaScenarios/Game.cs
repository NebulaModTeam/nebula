namespace NebulaScenarios;

// The peers of the current scenario, host first; shared between step classes by Reqnroll's context injection.
public class Game
{
    public Instance[] Peers { get; set; } = [];
}
