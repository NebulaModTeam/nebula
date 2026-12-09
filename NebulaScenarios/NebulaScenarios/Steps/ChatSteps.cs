using NebulaScenarios.Contracts;
using Reqnroll;

namespace NebulaScenarios.Steps;

// Chat as typed into the chat window, and what each peer's chat shows afterwards.
[Binding]
public class ChatSteps(Game game)
{
    private static readonly TimeSpan receiveTimeout = TimeSpan.FromSeconds(15);

    // Per peer, the messages taken from its agent so far in this scenario.
    private readonly Dictionary<string, List<ChatLine>> chats = [];

    [When("^(host|client [A-Z]) says \"(.+)\"$")]
    public async Task WhenPeerSays(string peer, string text)
    {
        await game.Peer(peer).Do(new SendChat { Text = text }, $"{peer} types a message");
    }

    // The command takes the player's name, which is its instance name.
    [When("^(host|client [A-Z]) whispers \"(.+)\" to (host|client [A-Z])$")]
    public async Task WhenPeerWhispers(string peer, string text, string to)
    {
        await game.Peer(peer).Do(new SendChat { Text = $"/whisper {game.Peer(to).Name} {text}" }, $"{peer} types a whisper");
    }

    [When("^(host|client [A-Z]) shares a link to (the home planet|another planet|another star)$")]
    public async Task WhenPeerSharesLink(string peer, Place place)
    {
        await game.Peer(peer).Do(new SendChatLink { Place = place }, $"{peer} sends a link to {place}");
    }

    [When("^(host|client [A-Z]) shares a link to a point on (the home planet|another planet|another star)$")]
    public async Task WhenPeerSharesPositionLink(string peer, Place place)
    {
        await game.Peer(peer).Do(new SendChatLink { Place = place, Position = true }, $"{peer} sends a link to a point on {place}");
    }

    [When("^(host|client [A-Z]) clicks the link in its chat$")]
    public async Task WhenPeerClicksLink(string peer)
    {
        await game.Peer(peer).Do(new ClickChatLink(), $"{peer} clicks the link");
    }

    [When("^(host|client [A-Z]) right-clicks the link in its chat$")]
    public async Task WhenPeerRightClicksLink(string peer)
    {
        await game.Peer(peer).Do(new ClickChatLink { Right = true }, $"{peer} right-clicks the link");
    }

    // Each command in turn; its answer must be in the chat before the next. A type of "-" accepts any, a text of "-" none.
    [When("^(host|client [A-Z]) types the commands:$")]
    public async Task WhenPeerTypesTheCommands(string peer, DataTable commands)
    {
        foreach (var row in commands.Rows)
        {
            var (command, type, text) = (row["command"], row["type"], row["text"]);
            var seen = (await Collect(peer)).Count;
            await game.Peer(peer).Do(new SendChat { Text = command }, $"{peer} types {command}");
            if (text == "-")
            {
                await game.PassBarrier();
                var extra = (await Collect(peer)).Skip(seen).ToList();
                Assert.IsEmpty(extra, $"{peer} got {string.Join(" | ", extra.Select(l => l.Text))} for {command}");
                continue;
            }
            var until = DateTime.UtcNow + receiveTimeout;
            while (!(await Collect(peer)).Skip(seen).Any(l => (type == "-" || l.Type == type) && l.Text.Contains(text)))
            {
                var got = string.Join(" | ", chats[peer].Skip(seen).Select(l => $"{l.Type}: {l.Text}"));
                Assert.IsLessThan(until, DateTime.UtcNow, $"{peer} typed {command} and expected {type} with {text}, got {got}");
                await Task.Delay(500);
            }
        }
    }

    [Then("^(host|client [A-Z]) receives \"(.+)\" from (host|client [A-Z])$")]
    public async Task ThenPeerGot(string peer, string text, string from)
    {
        await Got(peer, "PlayerMessage", game.Peer(from).Name, text);
    }

    // The whisper arrives labeled with its sender, whom the host sees as "[From NAME]".
    [Then("^(host|client [A-Z]) receives the whisper \"(.+)\" from (host|client [A-Z])$")]
    public async Task ThenPeerGotWhisper(string peer, string text, string from)
    {
        await Got(peer, "PlayerMessagePrivate", $"[From {game.Peer(from).Name}]", text);
    }

    [Then("^(host|client [A-Z]) receives no message with \"(.+)\"$")]
    public async Task ThenPeerGotNoMessage(string peer, string text)
    {
        await game.PassBarrier();
        var lines = await Collect(peer);
        Assert.IsEmpty(lines.Where(l => l.Text.Contains(text)).ToList(), $"messages with {text} at {peer}");
    }

    [Then("^(host|client [A-Z]) receives a message with \"(.+)\"$")]
    public async Task ThenPeerGotMessageWith(string peer, string text)
    {
        var until = DateTime.UtcNow + receiveTimeout;
        while (!(await Collect(peer)).Any(l => l.Text.Contains(text)))
        {
            Assert.IsLessThan(until, DateTime.UtcNow, $"{peer} got no message with {text}");
            await Task.Delay(500);
        }
    }

    [Then("^the navigation of (host|client [A-Z]) points to a place$")]
    public async Task ThenNavigationPointsToAPlace(string peer)
    {
        Assert.AreNotEqual(0, (await game.Peer(peer).Send(new GetStatus())).Indicator, $"navigation indicator of {peer}");
    }

    private async Task Got(string peer, string type, string user, string text)
    {
        var until = DateTime.UtcNow + receiveTimeout;
        while (!(await Collect(peer)).Any(l => l.Type == type && l.User == user && l.Text == text))
        {
            Assert.IsLessThan(until, DateTime.UtcNow, $"{peer} got no {type} {text} from {user}: {Describe(peer)}");
            await Task.Delay(500);
        }
    }

    private async Task<List<ChatLine>> Collect(string peer)
    {
        var lines = chats.TryGetValue(peer, out var known) ? known : chats[peer] = [];
        lines.AddRange(await game.Peer(peer).Send(new TakeChat()));
        return lines;
    }

    private string Describe(string peer)
    {
        return string.Join(" | ", chats[peer].Select(l => $"{l.Type} {l.User}: {l.Text}"));
    }
}
