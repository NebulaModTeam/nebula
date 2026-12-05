#region

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NebulaScenarios.Contracts;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#endregion

namespace NebulaScenarios.Agent;

// Logistics station settings by the names the steps use, e.g. "slot 1 max" or "route priority". Read gives each value
// in the form Change takes; Change goes through the station window's controls like a player.
public static class Stations
{
    private const double MetersPerAu = 40000.0;

    public static StationComponent First(PlanetFactory factory)
    {
        return factory?.transport.stationPool.FirstOrDefault(station => station != null && station.id > 0);
    }

    // The station id the window shows with its settings, 0 if none. A client's window hides them until the host's data arrived.
    public static int Shown()
    {
        var window = UIRoot.instance?.uiGame?.stationWindow;
        return window != null && window.active && window.panelDown.activeSelf ? window.stationId : 0;
    }

    public static ActionResult Open()
    {
        var station = First(GameMain.localPlanet?.factory);
        if (station == null)
        {
            return ActionResult.Of(Outcome.Missing, "no station on the local planet");
        }
        var inspect = GameMain.mainPlayer.controller.actionInspect;
        inspect.SetInspectee(EObjectType.None, station.entityId);
        return inspect.inspectId == station.entityId
            ? ActionResult.Of(Outcome.Done)
            : ActionResult.Of(Outcome.Rejected, "the station is out of reach");
    }

    public static SortedDictionary<string, string> Read(PlanetFactory factory, StationComponent station)
    {
        var settings = new SortedDictionary<string, string>();
        for (var i = 0; i < station.storage.Length; i++)
        {
            var store = station.storage[i];
            var slot = $"slot {i + 1}";
            settings[$"{slot} item"] = store.itemId.ToString();
            settings[$"{slot} max"] = store.max.ToString();
            settings[$"{slot} local logic"] = store.localLogic.ToString();
            settings[$"{slot} remote logic"] = store.remoteLogic.ToString();
            settings[$"{slot} keep mode"] = store.keepMode.ToString();
        }
        settings["groups"] = Groups(station.remoteGroupMask);
        settings["route priority"] = station.routePriority.ToString();
        settings["warp distance"] = Format(station.warpEnableDist / MetersPerAu, "AU");
        settings["name"] = factory.ReadExtraInfoOnEntity(station.entityId) ?? "";
        // A slider step is 50000 per tick: UIStationWindow.OnMaxChargePowerSliderValueChange
        settings["charge power"] = Format(factory.powerSystem.consumerPool[station.pcId].workEnergyPerTick * 60 / 1e6, "MW");
        return settings;
    }

    public static ActionResult Change(string setting, string value)
    {
        var window = UIRoot.instance.uiGame.stationWindow;
        if (Shown() == 0)
        {
            return ActionResult.Of(Outcome.Missing, "no station window shows its settings");
        }
        var station = window.transport.stationPool[window.stationId];
        var slot = Regex.Match(setting, "^slot (\\d+) (item|max|local logic|remote logic)$");
        if (slot.Success)
        {
            var index = int.Parse(slot.Groups[1].Value) - 1;
            if (index >= station.storage.Length)
            {
                return ActionResult.Of(Outcome.Missing, $"the station has {station.storage.Length} slots");
            }
            var storage = window.storageUIs[index];
            return slot.Groups[2].Value switch
            {
                "item" => PickItem(storage, int.Parse(value)),
                "max" => Slide(window, storage.maxSlider, int.Parse(value) / 100f),
                "local logic" => ChooseLogic(storage, false, value),
                _ => ChooseLogic(storage, true, value)
            };
        }
        switch (setting)
        {
            case "groups":
                return ToggleGroups(window, station, value);
            case "route priority":
                var priority = (int)Enum.Parse(typeof(ERemoteRoutePriority), value, true);
                var item = window.behaviorComboBox.ItemsData.IndexOf(priority);
                if (item < 0)
                {
                    return ActionResult.Of(Outcome.Rejected, $"{value} is not in the route priority list");
                }
                window.behaviorComboBox.itemIndex = item;
                return ActionResult.Of(Outcome.Done);
            case "warp distance":
                var au = Parse(value, "AU");
                for (var step = window.warperDistanceSlider.minValue; step <= window.warperDistanceSlider.maxValue; step++)
                {
                    if (Math.Abs(WarpAu(step) - au) < 1e-6)
                    {
                        return Slide(window, window.warperDistanceSlider, step);
                    }
                }
                return ActionResult.Of(Outcome.Rejected, $"no slider step gives {value}");
            case "name":
                // OnNameInputSubmit reads the field, not the event's argument.
                window.nameInput.text = value;
                window.nameInput.onEndEdit.Invoke(value);
                return ActionResult.Of(Outcome.Done);
            case "charge power":
                return Slide(window, window.maxChargePowerSlider, (float)(Parse(value, "MW") / 3));
            default:
                throw new ArgumentException($"Unknown station setting {setting}");
        }
    }

    private static ActionResult PickItem(UIStationStorage storage, int itemId)
    {
        Click(storage.selectItemButton);
        var picker = UIRoot.instance.uiGame.itemPicker;
        if (!picker.active)
        {
            return ActionResult.Of(Outcome.Rejected, "no item picker");
        }
        // What clicking the item's box does
        picker.selectedProto = LDB.items.Select(itemId) ?? throw new ArgumentException($"No item {itemId}");
        picker._Close();
        return ActionResult.Of(Outcome.Done);
    }

    // The game offers two options next to the current logic; picks the one that gives the wanted logic.
    private static ActionResult ChooseLogic(UIStationStorage storage, bool remote, string value)
    {
        var wanted = (ELogisticStorage)Enum.Parse(typeof(ELogisticStorage), value, true);
        var store = storage.station.storage[storage.index];
        var current = remote ? store.remoteLogic : store.localLogic;
        if (current == wanted)
        {
            return ActionResult.Of(Outcome.Done);
        }
        (remote ? storage.remoteSdButton : storage.localSdButton).onClick.Invoke();
        if (!storage.popupBoxRect.gameObject.activeSelf)
        {
            return ActionResult.Of(Outcome.Rejected, "no logic options, is the slot empty?");
        }
        Button option = null;
        if (storage.GetSuggestLogistic0(current) == wanted)
        {
            option = storage.optionButton0;
        }
        else if (storage.GetSuggestLogistic1(current) == wanted)
        {
            option = storage.optionButton1;
        }
        if (option == null)
        {
            return ActionResult.Of(Outcome.Rejected, $"no option from {current} to {wanted}");
        }
        option.onClick.Invoke();
        return ActionResult.Of(Outcome.Done);
    }

    // Group buttons by index, on the priority tab
    private static ActionResult ToggleGroups(UIStationWindow window, StationComponent station, string value)
    {
        var wanted = value == "none"
            ? 0L
            : value.Split(',').Aggregate(0L, (mask, group) => mask | (1L << int.Parse(group.Trim())));
        Click(window.prioritySettingTabBtn);
        // Shows the tab's buttons
        window._OnUpdate();
        for (var i = 0; i < window.groupBtns.Length; i++)
        {
            if (((station.remoteGroupMask ^ wanted) >> i & 1) != 0)
            {
                Click(window.groupBtns[i]);
            }
        }
        return station.remoteGroupMask == wanted
            ? ActionResult.Of(Outcome.Done)
            : ActionResult.Of(Outcome.Rejected, $"groups are {Groups(station.remoteGroupMask)}");
    }

    private static ActionResult Slide(UIStationWindow window, Slider slider, float value)
    {
        if (value < slider.minValue || value > slider.maxValue)
        {
            return ActionResult.Of(Outcome.Rejected, $"{value} is outside the slider's {slider.minValue} to {slider.maxValue}");
        }
        slider.value = value;
        Pointer.Release(window);
        return ActionResult.Of(Outcome.Done);
    }

    // What a left click does; the button must be shown.
    private static void Click(UIButton button)
    {
        button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
    }

    // UIStationWindow.OnWarperDistanceValueChange
    private static double WarpAu(float step)
    {
        return step < 1.5f ? 0.2 : step < 7.5f ? 0.5 * step - 0.5 : step < 16.5f ? step - 4 : step < 20.5f ? 2 * step - 20 : 60;
    }

    private static string Groups(long mask)
    {
        var groups = Enumerable.Range(0, 64).Where(i => (mask >> i & 1) != 0).ToList();
        return groups.Count == 0 ? "none" : string.Join(", ", groups);
    }

    private static string Format(double number, string unit)
    {
        return $"{number.ToString("0.###", CultureInfo.InvariantCulture)} {unit}";
    }

    // e.g. "12 AU"
    private static double Parse(string value, string unit)
    {
        return double.Parse(value.Replace(unit, "").Trim(), CultureInfo.InvariantCulture);
    }
}
