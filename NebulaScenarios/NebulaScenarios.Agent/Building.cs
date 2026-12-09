#region

using System.Linq;
using NebulaScenarios.Contracts;
using UnityEngine;

#endregion

namespace NebulaScenarios.Agent;

// Builds as a player does: build menu, then a click of the build tool.
public static class Building
{
    public static ActionResult Select(int itemId)
    {
        var item = LDB.items.Select(itemId);
        if (item == null || item.BuildIndex <= 0)
        {
            return ActionResult.Of(Outcome.Missing, $"item {itemId} is not in the build menu");
        }
        // Picking the item in hand again would put it away.
        if (GameMain.mainPlayer.inhandItemId == itemId)
        {
            return ActionResult.Of(Outcome.Done);
        }
        var menu = UIRoot.instance.uiGame.buildMenu;
        if (menu.currentCategory != item.BuildIndex / 100)
        {
            menu.OnCategoryButtonClick(item.BuildIndex / 100);
        }
        menu.OnChildButtonClick(item.BuildIndex % 100);
        return GameMain.mainPlayer.inhandItemId == itemId
            ? ActionResult.Of(Outcome.Done)
            : ActionResult.Of(Outcome.Rejected, $"{GameMain.mainPlayer.package.GetItemCount(itemId)} in inventory, " +
                                                $"unlocked {GameMain.history.ItemUnlocked(itemId)}");
    }

    public static ActionResult Click(float east, float north)
    {
        var player = GameMain.mainPlayer;
        var actionBuild = player.controller.actionBuild;
        var tool = actionBuild.clickTool;
        if (actionBuild.activeTool != tool)
        {
            return ActionResult.Of(Outcome.Missing, $"build tool {actionBuild.activeTool?.GetType().Name ?? "none"} is active");
        }
        Pointer.Click(tool, Pointer.Above(Surface.Offset(east, north)));
        if (!tool.cursorValid)
        {
            return ActionResult.Of(Outcome.Rejected, "no ground at the cursor");
        }
        var refused = tool.buildPreviews.Select(p => p.condition).Where(c => c != EBuildCondition.Ok).Distinct().ToList();
        return refused.Count == 0 ? ActionResult.Of(Outcome.Done) : ActionResult.Of(Outcome.Rejected, string.Join(", ", refused));
    }

    public static ActionResult SelectDismantle()
    {
        var menu = UIRoot.instance.uiGame.buildMenu;
        if (!menu.isDismantleMode)
        {
            menu.OnCategoryButtonClick(10);
        }
        return menu.isDismantleMode ? ActionResult.Of(Outcome.Done) : ActionResult.Of(Outcome.Rejected, "no dismantle mode");
    }

    public static ActionResult SelectUpgrade()
    {
        var menu = UIRoot.instance.uiGame.buildMenu;
        if (!menu.isUpgradeMode)
        {
            menu.OnCategoryButtonClick(11);
        }
        if (!menu.isUpgradeMode)
        {
            return ActionResult.Of(Outcome.Rejected, "no upgrade mode");
        }
        // The level button cycles through +1, +2, +3, -1, -2, -3.
        var tool = GameMain.mainPlayer.controller.actionBuild.upgradeTool;
        for (var i = 0; i < 6 && tool.upgradeLevel != 1; i++)
        {
            menu.OnUXLevelButtonClick(0);
        }
        return tool.upgradeLevel == 1 ? ActionResult.Of(Outcome.Done) : ActionResult.Of(Outcome.Rejected, $"upgrade level {tool.upgradeLevel}");
    }

    public static ActionResult ClickObject(int itemId, int index)
    {
        var actionBuild = GameMain.mainPlayer.controller.actionBuild;
        var tool = actionBuild.activeTool;
        if (tool != actionBuild.dismantleTool && tool != actionBuild.upgradeTool)
        {
            return ActionResult.Of(Outcome.Missing, $"build tool {tool?.GetType().Name ?? "none"} is active");
        }
        var factory = GameMain.localPlanet?.factory;
        var objIds = factory == null
            ? []
            : Enumerable.Range(1, factory.entityCursor - 1)
                .Where(i => factory.entityPool[i].id == i && factory.entityPool[i].protoId == itemId)
                .ToList();
        if (index >= objIds.Count)
        {
            return ActionResult.Of(Outcome.Missing, $"{objIds.Count} buildings of item {itemId} on the local planet");
        }
        ActionResult result;
        using (var pointer = new Pointer(Pointer.Above(factory.entityPool[objIds[index]].pos)))
        {
            // The tools act on the press and clear their previews then; read them while hovering before.
            pointer.Hover(tool);
            var target = tool.buildPreviews.FirstOrDefault(p => p.objId == objIds[index]);
            result = target == null ? ActionResult.Of(Outcome.Rejected, $"building {objIds[index]} not under the cursor, {Seen(tool)}")
                : target.condition != EBuildCondition.Ok ? ActionResult.Of(Outcome.Rejected, target.condition.ToString())
                : ActionResult.Of(Outcome.Done);
            pointer.Press(tool);
            pointer.Release(tool);
        }
        return result;
    }

    private static string Seen(BuildTool tool)
    {
        var raycast = tool.controller.cmd.raycast;
        var hits = raycast == null
            ? "no raycast"
            : string.Join(" ", raycast.castAll.Take(raycast.castAllCount).Select(h => $"{h.objType} {h.objId}"));
        return $"raycast hits [{hits}], previews [{string.Join(" ", tool.buildPreviews.Select(p => p.objId))}]";
    }
}
