#region

using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

#endregion

namespace NebulaScenarios.Agent;

// The agent's mouse. While a Pointer is held, the game reads its ray, button and window focus instead of the real
// ones (the *_Patch classes). Hover, Press and Release each run one frame of the build tool's tick, or of a window's
// update.
public sealed class Pointer : IDisposable
{
    private static Pointer held;

    private readonly Ray ray;
    private readonly bool onGUI = VFInput.onGUI;
    private readonly bool inScreen = VFInput.inScreen;
    private VFInput.InputValue button;

    public Pointer(Ray ray)
    {
        this.ray = ray;
        held = this;
        VFInput.onGUI = false;
        VFInput.inScreen = true;
    }

    public void Dispose()
    {
        held = null;
        VFInput.onGUI = onGUI;
        VFInput.inScreen = inScreen;
    }

    public void Hover(BuildTool tool)
    {
        Tick(tool, default);
    }

    public void Press(BuildTool tool)
    {
        Tick(tool, new VFInput.InputValue { value = 1f, pressing = true, onDown = true });
    }

    public void Release(BuildTool tool)
    {
        Tick(tool, new VFInput.InputValue { onUp = true });
    }

    // Ends a slider drag: Nebula sends slider changes on the frame the button is released.
    public static void Release(ManualBehaviour window)
    {
        using var pointer = new Pointer(default);
        pointer.button = new VFInput.InputValue { onUp = true };
        window._OnUpdate();
    }

    public static void Click(BuildTool tool, Ray ray)
    {
        using var pointer = new Pointer(ray);
        pointer.Press(tool);
        pointer.Release(tool);
    }

    // Straight down onto a point on the planet surface.
    // What a left click on a game button does; the button must be shown.
    public static void Click(UIButton button)
    {
        button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
    }

    // What clicking the item's box in the open item picker does; false if the picker is closed.
    public static bool PickItem(int itemId)
    {
        var picker = UIRoot.instance.uiGame.itemPicker;
        if (!picker.active)
        {
            return false;
        }
        picker.selectedProto = LDB.items.Select(itemId) ?? throw new ArgumentException($"No item {itemId}");
        picker._Close();
        return true;
    }

    public static Ray Above(Vector3 point)
    {
        var up = point.normalized;
        return new Ray(up * (point.magnitude + 20f), -up);
    }

    // Transpiler body: the method's mouse ray, button release and window focus become the Pointer's.
    public static IEnumerable<CodeInstruction> ReadPointer(IEnumerable<CodeInstruction> instructions, int calls)
    {
        var screenPointToRay = AccessTools.Method(typeof(Camera), nameof(Camera.ScreenPointToRay), [typeof(Vector3)]);
        var isFocused = AccessTools.PropertyGetter(typeof(Application), nameof(Application.isFocused));
        var mouseButtonUp = AccessTools.Method(typeof(Input), nameof(Input.GetMouseButtonUp), [typeof(int)]);
        var replaced = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(screenPointToRay))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(Pointer), nameof(ScreenPointToRay));
                replaced++;
            }
            else if (instruction.Calls(isFocused))
            {
                instruction.operand = AccessTools.Method(typeof(Pointer), nameof(IsFocused));
                replaced++;
            }
            else if (instruction.Calls(mouseButtonUp))
            {
                instruction.operand = AccessTools.Method(typeof(Pointer), nameof(GetMouseButtonUp));
                replaced++;
            }
            yield return instruction;
        }
        if (replaced != calls)
        {
            throw new InvalidOperationException($"Replaced {replaced} of {calls} mouse and focus reads, the code changed");
        }
    }

    public static Ray ScreenPointToRay(Camera camera, Vector3 position)
    {
        return held?.ray ?? camera.ScreenPointToRay(position);
    }

    public static bool GetMouseButtonUp(int button)
    {
        return held != null ? button == 0 && held.button.onUp : Input.GetMouseButtonUp(button);
    }

    public static bool IsFocused()
    {
        return held != null || Application.isFocused;
    }

    public static void OverrideButton(ref VFInput.InputValue value)
    {
        if (held != null)
        {
            value = held.button;
        }
    }

    // What the player controller and PlayerAction_Build do in a frame, for this tool.
    private void Tick(BuildTool tool, VFInput.InputValue state)
    {
        button = state;
        tool.controller.cmd.raycast?.GameTick();
        tool._GameTick(GameMain.gameTick);
    }
}
