#region

using System.Linq;
using NebulaScenarios.Contracts;
using NebulaWorld;
using NebulaWorld.MonoBehaviours.Local.Chat;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

public static class UiState
{
    public static Ui Capture()
    {
        var minimap = UIRoot.instance.uiGame.planetGlobe.minimapControl.playerDot.transform.parent;
        using (Multiplayer.Session.World.GetRemotePlayersModels(out var models))
        {
            return new Ui
            {
                ChatWindows = InScene<ChatWindow>() + InScene<IMGUIChatView>(),
                // Named in RemotePlayerMovement.OnEnable
                MinimapNames = minimap.Cast<Transform>().Count(child => child.name == "playerName(Clone)"),
                OtherPlayers = models.Count
            };
        }
    }

    // Inactive ones too; leaves out prefabs.
    private static int InScene<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>().Count(component => component.gameObject.scene.IsValid());
    }
}
