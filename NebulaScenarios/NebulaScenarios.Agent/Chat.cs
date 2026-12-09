#region

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using NebulaModel.DataStructures.Chat;
using NebulaScenarios.Contracts;
using NebulaWorld.Chat;
using NebulaWorld.Chat.ChatLinks;
using NebulaWorld.MonoBehaviours.Local.Chat;
using TMPro;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Chat as a player uses it: text typed into the chat window's input and submitted, links clicked in a message.
public static class Chat
{
    private static readonly List<ChatLine> received = [];

    public static void Record()
    {
        ChatService.Instance.OnMessageAdded += message =>
        {
            lock (received)
            {
                received.Add(new ChatLine { Type = message.MessageType.ToString(), User = message.UserName, Text = message.MessageText });
            }
        };
    }

    public static List<ChatLine> Take()
    {
        lock (received)
        {
            var taken = received.ToList();
            received.Clear();
            return taken;
        }
    }

    public static ActionResult Send(string text)
    {
        // Inactive windows are in the scene too.
        var window = Resources.FindObjectsOfTypeAll<ChatWindow>().FirstOrDefault(w => w.gameObject.scene.IsValid());
        if (window == null)
        {
            return ActionResult.Of(Outcome.Missing, "no chat window");
        }
        window.Show();
        Traverse.Create(window).Field<TMP_InputField>("chatBox").Value.text = text;
        Traverse.Create(window).Method("TrySendMessage").GetValue();
        window.Hide();
        return ActionResult.Of(Outcome.Done);
    }

    // The link the map ping and /who put into a message.
    public static ActionResult SendLink(Place place, bool position)
    {
        var planet = Travel.Planet(place);
        if (planet == null)
        {
            return ActionResult.Of(Outcome.Missing, $"no planet for {place}");
        }
        var text = position
            ? NavigateChatLinkHandler.FormatNavigateToPlanetPos(planet.id, planet.birthPoint, planet.displayName)
            : place == Place.OtherStar
                ? NavigateChatLinkHandler.FormatNavigateToAstro(planet.star.astroId, planet.star.displayName)
                : NavigateChatLinkHandler.FormatNavigateToAstro(planet.astroId, planet.displayName);
        return Send(text);
    }

    // What ChatLinkTrigger does with the link under the mouse.
    public static ActionResult ClickLink(bool right)
    {
        var link = ChatService.Instance.MessageHistory.Reverse()
            .Select(message => Regex.Match(message.MessageText, "<link=\"([^\"]+)\">"))
            .FirstOrDefault(match => match.Success);
        if (link == null)
        {
            return ActionResult.Of(Outcome.Missing, "no message with a link");
        }
        var id = RichChatLinkRegistry.ParseRichText(link.Groups[1].Value, out var data);
        var handler = RichChatLinkRegistry.GetChatLinkHandler(id);
        if (handler == null)
        {
            return ActionResult.Of(Outcome.Missing, $"no handler for link {id}");
        }
        if (right)
        {
            handler.OnRightClick(data);
        }
        else
        {
            handler.OnClick(data);
        }
        return ActionResult.Of(Outcome.Done);
    }
}
