namespace NebulaScenarios.Contracts;

// Writes the game's frame to BepInEx/screenshots/<instance>-<Name>.png at Scale times the window size and returns the
// path as the game sees it. The file appears at the end of the frame: wait for ScreenshotSaved.
public class TakeScreenshot : Command<string>
{
    public string Name { get; set; }
    public int Scale { get; set; } = 2;

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}

// Whether the file at Path, from TakeScreenshot, is complete.
public class ScreenshotSaved : Command<bool>
{
    public string Path { get; set; }

    public override object Accept(ICommandHandler handler) => handler.Handle(this);
}
