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

using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RPGCreator.SDK.Inputs;
using RPGCreator.Shared.Types;
using SDL3;

namespace RPGCreator.RuntimeLib.FNA;

public sealed class FnaInputSource(Game game) : IInputSource
{
    private static readonly StringName SourceName = new("FNA_InputSource");

    public StringName GetInputSourceName() => SourceName;

    public RawMouseData GetRawMouseData()
    {
        if (game is { IsActive: false })
        {
            return new RawMouseData(0, 0, 0, 0, MouseButton.None, IsInsideWindow: false);
        }

        var state = Mouse.GetState();
        MouseButton buttons = MouseButton.None;

        if (state.LeftButton == ButtonState.Pressed)     buttons |= MouseButton.Left;
        if (state.MiddleButton == ButtonState.Pressed)   buttons |= MouseButton.Middle;
        if (state.RightButton == ButtonState.Pressed)    buttons |= MouseButton.Right;
        if (state.XButton1 == ButtonState.Pressed)       buttons |= MouseButton.XButton1;
        if (state.XButton2 == ButtonState.Pressed)       buttons |= MouseButton.XButton2;

        bool isInside = true;
        if (game != null)
        {
            var vp = game.GraphicsDevice.Viewport;
            isInside = state.X >= 0 && state.Y >= 0 && state.X < vp.Width && state.Y < vp.Height;
        }

        return new RawMouseData(
            X: state.X,
            Y: state.Y,
            Scroll: state.ScrollWheelValue,
            HScroll: 0,
            Buttons: buttons,
            IsInsideWindow: isInside
        );
    }

    public RawKeyboardData GetRawKeyboardData()
    {
        var state = Keyboard.GetState();
        var fnaPressedKeys = state.GetPressedKeys();

        ReadOnlySpan<KeyboardKeys> pressedKeys = MemoryMarshal.Cast<Keys, KeyboardKeys>(fnaPressedKeys.AsSpan());

        var modState = SDL.SDL_GetModState();
        var capsLock = (modState & SDL.SDL_Keymod.SDL_KMOD_CAPS) != 0;
        var numLock = (modState & SDL.SDL_Keymod.SDL_KMOD_NUM) != 0;

        return new RawKeyboardData(
            pressedKeys: pressedKeys,
            capsLock: capsLock,
            numLock: numLock
        );
    }
}
