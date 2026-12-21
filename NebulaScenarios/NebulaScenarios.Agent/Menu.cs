#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NebulaWorld;
using UnityEngine;
using UnityEngine.UI;

#endregion

namespace NebulaScenarios.Agent;

// Drives the game's and Nebula's menus by invoking their buttons, as a click would.
public static class Menu
{
    public static void HostNewGame(int seed, int? starCount, bool sandbox)
    {
        Click("Main Menu/button-group/button-multiplayer");
        Click("Main Menu/multiplayer-menu/button-multiplayer");
        var galaxySelect = UIRoot.instance.galaxySelect;
        galaxySelect.seedInput.text = seed.ToString();
        galaxySelect.OnSeedInputSubmit(galaxySelect.seedInput.text);
        if (starCount != null)
        {
            galaxySelect.starCountSlider.value = starCount.Value;
        }
        galaxySelect.sandboxToggle.toggle.isOn = sandbox;
    }

    // The save list opens with the menu's own button; the entry is picked as a click would.
    public static void HostSavedGame(string name)
    {
        Click("Main Menu/button-group/button-multiplayer");
        Click("Main Menu/multiplayer-menu/button-new");
        var window = UIRoot.instance.loadGameWindow;
        var entries = (List<UIGameSaveEntry>)typeof(UILoadGameWindow).GetField("entries", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(window);
        window.selected = entries.FirstOrDefault(e => e.saveName == name) ?? throw new InvalidOperationException($"No save {name}");
        window.OnLoadClick(0);
    }

    public static void JoinGame(string address)
    {
        Click("Main Menu/button-group/button-multiplayer");
        Click("Main Menu/multiplayer-menu/button-continue");
        var joinMenu = Find("Nebula - Multiplayer Menu");
        Descendant(joinMenu, "Host IP Address").GetComponentInChildren<InputField>().text = address;
        Descendant(joinMenu, "Password (optional)").GetComponentInChildren<InputField>().text = string.Empty;
        joinMenu.Find("start-button").GetComponent<Button>().onClick.Invoke();
    }

    public static void StartGame()
    {
        // Like a player, not on a closed lobby, e.g. while the game started by the press before loads.
        if (!UIRoot.instance.galaxySelect.active)
        {
            return;
        }
        // As a player closes the host's "please wait" before starting again
        InGamePopup.FadeOut();
        Click("Galaxy Select/start-button");
    }

    public static string Popup()
    {
        var stack = UIMessageBox.messageStack;
        return stack is { Count: > 0 } ? stack[stack.Count - 1]?.m_TitleText.text : null;
    }

    public static void LeaveGame()
    {
        if (Multiplayer.IsActive && Multiplayer.Session.IsInLobby)
        {
            Click("Galaxy Select/cancel-button");
            return;
        }
        var uiGame = UIRoot.instance.uiGame;
        // The first Esc shuts the open windows. Without it the game keeps the inspected station into the next game,
        // and that game's station with the same id does not open on the first click.
        uiGame.ShutPlayerInventory();
        uiGame.ShutAllFunctionWindow();
        var escMenu = uiGame.escMenu;
        escMenu._Open();
        // Exit to main menu
        escMenu.button5.onClick.Invoke();
    }

    private static void Click(string path)
    {
        Find(path).GetComponent<Button>().onClick.Invoke();
    }

    // Transform.Find also finds inactive children, unlike GameObject.Find.
    private static Transform Find(string path)
    {
        return GameObject.Find("Overlay Canvas").transform.Find(path) ??
               throw new InvalidOperationException($"UI element {path} not found");
    }

    private static Transform Descendant(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ??
               throw new InvalidOperationException($"UI element {name} not found below {root.name}");
    }
}
