namespace NebulaScenarios.Contracts;

// Player actions: what a player can try through the UI. A refusal by the game is a valid result.

// Picks a building from the build menu into the hand.
public class SelectBuilding : Command<ActionResult>
{
    public int ItemId { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Switches the build menu to dismantling.
public class SelectDismantle : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Switches the build menu to upgrading by one grade.
public class SelectUpgrade : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// One click of the dismantle or upgrade tool on the Index-th building of ItemId on the local planet, by entity id.
public class ClickObject : Command<ActionResult>
{
    public int ItemId { get; set; }
    public int Index { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Opens the window of the first station on the local planet, as clicking it does.
public class OpenStation : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Changes a setting in the open station window through its controls, by the names and values GetStation uses.
public class ChangeStation : Command<ActionResult>
{
    public string Setting { get; set; }
    public string Value { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Opens or shuts the starmap, as its key does.
public class SetStarmap : Command<ActionResult>
{
    public bool Open { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Adds a route for the item from the local planet to another planet of its star, in the open starmap like a player.
public class AddPlanetRoute : Command<ActionResult>
{
    public int ItemId { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// One click of the build tool on the ground, East and North meters away from the player.
public class ClickBuild : Command<ActionResult>
{
    public float East { get; set; }
    public float North { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
