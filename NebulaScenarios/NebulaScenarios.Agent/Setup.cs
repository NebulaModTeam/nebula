#region

using System;
using System.Linq;

#endregion

namespace NebulaScenarios.Agent;

// Setup shortcuts: write the game state directly, like the sandbox tools do.
public static class Setup
{
    public static int GiveItems(int itemId, int count)
    {
        _ = LDB.items.Select(itemId) ?? throw new ArgumentException($"No item {itemId}");
        return GameMain.mainPlayer.TryAddItemToPackage(itemId, count, 0, false);
    }

    public static void UnlockItem(int itemId)
    {
        var history = GameMain.history;
        if (history.ItemUnlocked(itemId))
        {
            return;
        }
        var item = LDB.items.Select(itemId) ?? throw new ArgumentException($"No item {itemId}");
        var recipes = item.recipes.Select(recipe => recipe.ID).ToList();
        var tech = LDB.techs.dataArray.FirstOrDefault(t => t.Published && t.UnlockRecipes.Any(recipes.Contains)) ??
                   throw new ArgumentException($"No tech unlocks item {itemId}");
        // What the sandbox tech tree does
        history.UnlockTechUnlimitedWithAllPre(tech.ID);
    }

    public static string UnlockTech(int techId)
    {
        var tech = LDB.techs.Select(techId) ?? throw new ArgumentException($"No tech {techId}");
        GameMain.history.UnlockTechUnlimitedWithAllPre(techId);
        return tech.name;
    }

    // The globe map's teleport; the player lands after a short fall.
    public static void MovePlayer(float east, float north)
    {
        var player = GameMain.mainPlayer;
        if (player.planetData == null)
        {
            throw new InvalidOperationException("The local player is not on a planet");
        }
        UIRoot.instance.uiGame.globemap.LocalPlanetTeleport(Surface.Offset(east, north).normalized * player.position.magnitude);
    }

    public static int LoadWarpers(int count)
    {
        var warpers = GameMain.mainPlayer.mecha.warpStorage;
        return warpers.AddItem(Travel.WarperItemId, count, 0, out _);
    }

    public static void UnlockFunctions(int[] functions)
    {
        var techs = LDB.techs.dataArray.Where(t => t.Published && t.UnlockFunctions.Any(functions.Contains)).ToList();
        foreach (var tech in techs)
        {
            GameMain.history.UnlockTechUnlimitedWithAllPre(tech.ID);
        }
    }
}
