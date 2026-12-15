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

// Unlocks the tech with its prerequisites; returns its name in the game's language. Host only.
public class UnlockTech : Command<string>
{
    public int TechId { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Teleports the local player along the ground of the local planet.
public class MovePlayer : Command<Done>
{
    public float East { get; set; }
    public float North { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

public enum Place
{
    // The planet the galaxy starts on
    HomePlanet,
    // The first other solid planet of the local star
    OtherPlanet,
    // The first solid planet of the star nearest to the local one
    OtherStar,
    // In space above the home planet, in its star's range
    Orbit,
    // Between the stars, in no star's range
    DeepSpace
}

// To the place by the game's own fast travel, as the sandbox starmap does it. Returns the planet it goes to, 0 for deep
// space, once started; the runner waits for it in GetStatus.
public class TravelTo : Command<int>
{
    public Place Place { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Into the mecha's warper slot; returns how many fit.
public class LoadWarpers : Command<int>
{
    public int Count { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Unlocks every tech with one of the unlock functions (GameHistoryData.UnlockTechFunction), with prerequisites. Host only.
public class UnlockFunctions : Command<Done>
{
    public int[] Functions { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
