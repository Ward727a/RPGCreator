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

using System.Numerics;
using FontStashSharp;
using RPGCreator.SDK.Services.RuntimeService;

namespace RPGCreator.RuntimeLib.GameUI;

public sealed class RpgFont(string fontName, string fontPath, SpriteFontBase spriteFont) : IRpgFont
{
    public string FontPath { get; } = fontPath;
    public string FontName { get; } = fontName;
    public float FontSize => InternalFont.FontSize;
    public int LineHeight => InternalFont.LineHeight;
    public SpriteFontBase InternalFont { get; } = spriteFont;

    public (float x1, float y1, float x2, float y2) TextBounds(
        string text,
        Vector2 position,
        Vector2? scale = null,
        float characterSpacing = 0f,
        float lineSpacing = 0f,
        FontSpecialEffects effect = FontSpecialEffects.None,
        int effectAmount = 0)
    {
        var bounds = InternalFont.TextBounds(text, position, scale, characterSpacing, lineSpacing, (FontSystemEffect)effect, effectAmount);
        return (bounds.X, bounds.Y, bounds.X2, bounds.Y2);
    }

    public Vector2 MeasureString(
        string text,
        Vector2? scale = null,
        float characterSpacing = 0f,
        float lineSpacing = 0f,
        FontSpecialEffects specialEffects = FontSpecialEffects.None,
        int effectAmount = 0)
    {
        if (string.IsNullOrEmpty(text))
            return new Vector2(0, LineHeight);

        return InternalFont.MeasureString(text, scale, characterSpacing, lineSpacing, (FontSystemEffect)specialEffects, effectAmount);
    }
}
