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
}
