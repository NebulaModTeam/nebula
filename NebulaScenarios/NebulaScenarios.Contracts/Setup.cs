namespace NebulaScenarios.Contracts;

// Shortcuts to a scenario's starting state; they write the game state directly instead of taking the player path.

// Into the local player's inventory; returns how many fit.
public class GiveItems : Command<int>
{
    public int ItemId { get; set; }
    public int Count { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Unlocks the tech that unlocks the item, with its prerequisites. Host only, the host syncs it.
public class UnlockItem : Command<Done>
{
    public int ItemId { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
