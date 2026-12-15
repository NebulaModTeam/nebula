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

// Types the text into the chat box and submits it, as Enter does.
public class SendChat : Command<ActionResult>
{
    public string Text { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Sends a chat message with a navigate link to the place's planet or star, or to a point on its planet.
public class SendChatLink : Command<ActionResult>
{
    public Place Place { get; set; }
    public bool Position { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Clicks (or right-clicks) the first link of the latest chat message that has one, as the chat window does on a click.
public class ClickChatLink : Command<ActionResult>
{
    public bool Right { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Flies to the place with a player's controls, warping between stars; see Pilot in the agent. Returns the planet it flies
// to, 0 for a point in space, once started; the runner waits for it in GetStatus. Needs the mecha's thrusters.
public class FlyTo : Command<int>
{
    public Place Place { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Turns the ship toward the place, as the mouse does.
public class AimAt : Command<ActionResult>
{
    public Place Place { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// One press of the warp key: starts the warp, or ends it while warping.
public class PressWarp : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// The death panel's reassemble button: back to life where the player died.
public class Respawn : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// The sandbox build menu's reform all (or its revert) on the local planet.
public class ReformPlanet : Command<ActionResult>
{
    public bool Revert { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// The sandbox tech tree's unlock of one tech, without its prerequisites.
public class UnlockInTechTree : Command<ActionResult>
{
    public int TechId { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Opens the mecha editor, gives the mecha a color of its own, applies it and closes the editor.
public class ApplyMechaAppearance : Command<ActionResult>
{
    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
