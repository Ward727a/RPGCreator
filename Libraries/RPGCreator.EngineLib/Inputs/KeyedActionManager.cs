// RPG Creator - Open-source RPG Engine.
// (c) 2026 Ward
// 
// This file is part of RPG Creator and is distributed under the Apache 2.0 License.
// You are free to use, modify, and distribute this file under the terms of the Apache 2.0 License.
// See LICENSE for details.
// 
// ---
// 
// Ce fichier fait partie de RPG Creator et est distribué sous licence Apache 2.0.
// Vous êtes libre de l'utiliser, de le modifier et de le distribuer sous les termes de la licence Apache 2.0.
// Voir LICENSE pour plus de détails.
// 
// Contact:
// => Mail: Ward727a@gmail.com
//    Please use this object: "RPG Creator [YourObject]"
// => Discord: ward727
// 
// For urgent inquiries, sending both an email and a message on Discord is highly recommended for a quicker response.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CommunityToolkit.HighPerformance;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Inputs;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.EngineLib.Inputs;

[EngineService(typeof(IKeyedActionManager))]
public class KeyedActionManager : IKeyedActionManager
{
    private static readonly ScopedLogger Logger = SDK.Common.Logging.Logger.ForContext<KeyedActionManager>();

    private readonly List<InputTriggerEmpty> _triggerBinding = new();
    private readonly Dictionary<string, BindedAction> _bindedActions = new();
    private readonly Dictionary<string, AxisValue> _axisValues = new();

    // Tracks action states per frame for ECS polling (IsActionPressed / WasActionJustPressed)
    private readonly HashSet<string> _pressedActionsThisFrame = new();
    private readonly HashSet<string> _justPressedActionsThisFrame = new();

    public KeyedActionManager()
    {
        RegisterDefaultGameplayBindings();
    }

    /// <summary>
    /// Sets up default movement axes (WASD + ZQSD + Arrows) and standard actions ("run", "interact") out of the box.
    /// Can be freely rebound by the user or player.
    /// </summary>
    public void RegisterDefaultGameplayBindings()
    {
        // Horizontal Axis: D / Right (+1), A / Q / Left (-1)
        SetAxisBinding("move_horizontal", KeyboardKeys.D, KeyboardKeys.A);
        SetAxisBinding("move_horizontal", KeyboardKeys.D, KeyboardKeys.Q);
        SetAxisBinding("move_horizontal", KeyboardKeys.Right, KeyboardKeys.Left);

        // Vertical Axis: S / Down (+1), W / Z / Up (-1)
        SetAxisBinding("move_vertical", KeyboardKeys.S, KeyboardKeys.W);
        SetAxisBinding("move_vertical", KeyboardKeys.S, KeyboardKeys.Z);
        SetAxisBinding("move_vertical", KeyboardKeys.Down, KeyboardKeys.Up);

        // Standard Actions
        SetBinding(KeyboardKeys.LeftShift, "run");
        SetBinding(KeyboardKeys.RightShift, "run");
        SetBinding(KeyboardKeys.E, "interact");
        SetBinding(KeyboardKeys.Space, "interact");
    }

    public void Update(IInputsService inputs)
    {
        ResetInputAxis();
        _pressedActionsThisFrame.Clear();
        _justPressedActionsThisFrame.Clear();

        if (_triggerBinding.Count <= 0)
            return;

        var keyboardState = inputs.KeyboardState;
        var mouseState = inputs.MouseState;

        var ctrlHeld = keyboardState.IsKeyPressed(KeyboardKeys.LeftControl) || keyboardState.IsKeyPressed(KeyboardKeys.RightControl);
        var altHeld = keyboardState.IsKeyPressed(KeyboardKeys.LeftAlt) || keyboardState.IsKeyPressed(KeyboardKeys.RightAlt);
        var shiftHeld = keyboardState.IsKeyPressed(KeyboardKeys.LeftShift) || keyboardState.IsKeyPressed(KeyboardKeys.RightShift);
        var scrollDelta = mouseState.WheelDelta;

        var triggerSpan = _triggerBinding.AsSpan();

        foreach (var trigger in triggerSpan)
        {
            if (trigger is InputTrigger inputTrigger)
            {
                var actionName = inputTrigger.ActionName;
                if (string.IsNullOrEmpty(actionName))
                    continue;

                bool isHeld = trigger switch
                {
                    KeyTrigger kt => keyboardState.IsKeyPressed(kt.Key),
                    MouseTrigger mt => mouseState.IsButtonPressed(mt.Button),
                    ScrollTrigger st => st.Type switch
                    {
                        ScrollType.Up => scrollDelta > 0,
                        ScrollType.Down => scrollDelta < 0,
                        _ => false
                    },
                    _ => false
                };

                bool isJustPressed = trigger switch
                {
                    KeyTrigger kt => keyboardState.WasKeyJustPressed(kt.Key),
                    MouseTrigger mt => mouseState.WasButtonJustPressed(mt.Button),
                    ScrollTrigger st => st.Type switch
                    {
                        ScrollType.Up => scrollDelta > 0,
                        ScrollType.Down => scrollDelta < 0,
                        _ => false
                    },
                    _ => false
                };

                if (isHeld)
                    _pressedActionsThisFrame.Add(actionName);
                if (isJustPressed)
                    _justPressedActionsThisFrame.Add(actionName);

                // Also invoke callback if a BindedAction callback was registered
                if (_bindedActions.TryGetValue(actionName, out var bindedAction))
                {
                    if (bindedAction.ShouldCtrlBeHeld != ctrlHeld ||
                        bindedAction.ShouldAltBeHeld != altHeld ||
                        bindedAction.ShouldShiftBeHeld != shiftHeld)
                        continue;

                    if ((bindedAction.IsContinuous && isHeld) || (!bindedAction.IsContinuous && isJustPressed))
                    {
                        bindedAction.Action?.Invoke();
                    }
                }
            }
            else if (trigger is KeyAxisTrigger keyAxisTrigger)
            {
                ref var axis = ref CollectionsMarshal.GetValueRefOrNullRef(_axisValues, keyAxisTrigger.AxisName);
                if (Unsafe.IsNullRef(ref axis))
                    continue;

                if (keyboardState.IsKeyPressed(keyAxisTrigger.Key))
                {
                    axis.Value = Math.Clamp(axis.Value + keyAxisTrigger.Scale, axis.MinValue, axis.MaxValue);
                }
            }
        }
    }

    public bool IsActionPressed(string actionName) => _pressedActionsThisFrame.Contains(actionName);

    public bool WasActionJustPressed(string actionName) => _justPressedActionsThisFrame.Contains(actionName);

    public IReadOnlyList<InputTriggerEmpty> GetBindings() => _triggerBinding;

    public float GetAxis(string axisName)
    {
        return _axisValues.TryGetValue(axisName, out var axis) ? axis.Value : 0f;
    }

    public float SetAxisBinding(string axisName, KeyboardKeys positiveKey, KeyboardKeys negativeKey, float minValue = -1f, float maxValue = 1f)
    {
        if (!_axisValues.ContainsKey(axisName))
        {
            _axisValues[axisName] = new AxisValue
            {
                Value = 0f,
                MinValue = minValue,
                MaxValue = maxValue
            };
        }

        var posTrigger = new KeyAxisTrigger(positiveKey, axisName, 1f);
        var negTrigger = new KeyAxisTrigger(negativeKey, axisName, -1f);

        if (!_triggerBinding.Contains(posTrigger))
            _triggerBinding.Add(posTrigger);
        if (!_triggerBinding.Contains(negTrigger))
            _triggerBinding.Add(negTrigger);

        return 0f;
    }

    public bool RegisterAction(string actionName, Action action, bool isContinuous = false, bool shouldCtrlBeHeld = false, bool shouldAltBeHeld = false, bool shouldShiftBeHeld = false, bool overrideIfExists = false)
    {
        if (_bindedActions.ContainsKey(actionName) && !overrideIfExists)
            return false;

        _bindedActions[actionName] = new BindedAction(action, isContinuous, shouldCtrlBeHeld, shouldAltBeHeld, shouldShiftBeHeld);
        return true;
    }

    public bool UnregisterAction(string actionName) => _bindedActions.Remove(actionName);

    private static bool PredicateKeyTrigger(InputTriggerEmpty trigger, KeyboardKeys awaitedKey, string? awaitedActionName = null)
        => trigger is KeyTrigger kt && kt.Key == awaitedKey && (awaitedActionName == null || kt.ActionName == awaitedActionName);

    public bool SetBinding(KeyboardKeys key, string? actionName)
    {
        if (_triggerBinding.Exists(t => PredicateKeyTrigger(t, key, actionName)))
            return UnsetBinding(key, actionName);

        if (actionName == null)
            return false;

        _triggerBinding.Add(new KeyTrigger(key, actionName));
        return true;
    }

    private static bool PredicateScrollTrigger(InputTriggerEmpty trigger, ScrollType awaitedScrollType, string? awaitedActionName = null)
        => trigger is ScrollTrigger st && st.Type == awaitedScrollType && (awaitedActionName == null || st.ActionName == awaitedActionName);

    public bool SetBinding(ScrollType scrollType, string? actionName)
    {
        if (_triggerBinding.Exists(t => PredicateScrollTrigger(t, scrollType, actionName)))
            return UnsetBinding(scrollType, actionName);

        if (actionName == null)
            return false;

        _triggerBinding.Add(new ScrollTrigger(scrollType, actionName));
        return true;
    }

    private static bool PredicateMouseTrigger(InputTriggerEmpty trigger, MouseButton awaitedButton, string? awaitedActionName = null)
        => trigger is MouseTrigger mt && mt.Button == awaitedButton && (awaitedActionName == null || mt.ActionName == awaitedActionName);

    public bool SetBinding(MouseButton button, string? actionName)
    {
        if (_triggerBinding.Exists(t => PredicateMouseTrigger(t, button, actionName)))
            return UnsetBinding(button, actionName);

        if (actionName == null)
            return false;

        _triggerBinding.Add(new MouseTrigger(button, actionName));
        return true;
    }

    public bool UnsetBinding(KeyboardKeys key, string? actionName = null)
        => _triggerBinding.RemoveAll(t => PredicateKeyTrigger(t, key, actionName)) > 0;

    public bool UnsetBinding(MouseButton button, string? actionName = null)
        => _triggerBinding.RemoveAll(t => PredicateMouseTrigger(t, button, actionName)) > 0;

    public bool UnsetBinding(ScrollType scrollType, string? actionName = null)
        => _triggerBinding.RemoveAll(t => PredicateScrollTrigger(t, scrollType, actionName)) > 0;

    public void ResetInputAxis()
    {
        foreach (var axisKey in _axisValues.Keys)
        {
            ref var axis = ref CollectionsMarshal.GetValueRefOrNullRef(_axisValues, axisKey);
            if (!Unsafe.IsNullRef(ref axis))
                axis.Value = 0f;
        }
    }
}