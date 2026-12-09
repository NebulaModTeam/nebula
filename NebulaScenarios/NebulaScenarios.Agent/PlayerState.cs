#region

using System.Linq;
using NebulaScenarios.Contracts;
using NebulaWorld;
using NebulaWorld.MonoBehaviours.Remote;

#endregion

namespace NebulaScenarios.Agent;

// The players as this peer holds them: itself from the game, the others from what they last sent.
public static class PlayerState
{
    private static RemotePlayerModel Model(string name)
    {
        using (Multiplayer.Session.World.GetRemotePlayersModels(out var models))
        {
            return models.Values.FirstOrDefault(model => model.Username == name);
        }
    }

    public static PlayerViews Capture()
    {
        var player = GameMain.mainPlayer;
        var planet = GameMain.localPlanet;
        var views = new PlayerViews
        {
            Local = new PlayerView
            {
                Name = Multiplayer.Session.LocalPlayer.Data.Username,
                PlanetId = planet?.id ?? 0,
                StarId = GameMain.localStar?.id ?? 0,
                Position = Surface.ToArray(player.position),
                UPosition = [player.uPosition.x, player.uPosition.y, player.uPosition.z],
                Speed = planet?.GetUniversalVelocityAtLocalPoint(GameMain.gameTime, player.position).magnitude ?? player.uVelocity.magnitude,
                Alive = player.isAlive,
                Warping = player.warping,
                Appearance = Appearance.Hash(player.mecha.appearance)
            }
        };
        using (Multiplayer.Session.World.GetRemotePlayersModels(out var models))
        {
            foreach (var model in models.Values)
            {
                var last = model.Movement.GetLastPosition();
                var onPlanet = last.LocalPlanetId > 0;
                var effect = model.PlayerTransform.GetComponentInChildren<RemoteWarpEffect>();
                views.Others.Add(new PlayerView
                {
                    Name = model.Username,
                    PlanetId = onPlanet ? last.LocalPlanetId : 0,
                    // Only a planet tells the star; the packet has none.
                    StarId = onPlanet ? last.LocalPlanetId / 100 : 0,
                    Position = onPlanet ? [last.LocalPlanetPosition.x, last.LocalPlanetPosition.y, last.LocalPlanetPosition.z] : null,
                    UPosition = [last.UPosition.x, last.UPosition.y, last.UPosition.z],
                    Alive = model.PlayerInstance.isAlive,
                    Warping = effect != null && effect.WarpState > 0,
                    Appearance = Appearance.Hash(model.MechaInstance.appearance)
                });
            }
        }
        var combat = Multiplayer.Session.Combat;
        foreach (var other in views.Others)
        {
            var model = Model(other.Name);
            if (model == null || !combat.IndexByPlayerId.TryGetValue(model.PlayerId, out var index))
            {
                continue;
            }
            var held = combat.Players[index];
            views.Logic.Add(new PlayerView
            {
                Name = other.Name,
                PlanetId = System.Math.Max(0, held.planetId),
                Position = Surface.ToArray(held.position),
                UPosition = [held.uPosition.x, held.uPosition.y, held.uPosition.z],
                Alive = held.isAlive
            });
        }
        return views;
    }

    public static MechaState Mecha()
    {
        var player = GameMain.mainPlayer;
        var mecha = player.mecha;
        return new MechaState
        {
            CoreEnergy = mecha.coreEnergy,
            CoreEnergyCap = mecha.coreEnergyCap,
            ReactorEnergy = mecha.reactorEnergy,
            Fuel = mecha.reactorStorage.grids.Sum(grid => grid.count),
            IdleDrones = mecha.constructionModule.droneIdleCount,
            Drones = mecha.constructionModule.droneCount
        };
    }
}
