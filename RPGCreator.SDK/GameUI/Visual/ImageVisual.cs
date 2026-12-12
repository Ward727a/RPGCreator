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
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.GameUI.Visual;

public class ImageVisual : BaseVisual
{
    public Texture2D? Texture { get; set; }
    public Color TintColor { get; set; } = Color.White;
    public bool PreserveAspectRatio { get; set; }

    protected override void DrawVisualAt(IUiRendererContext context, Vector2 drawPosition, Vector2 drawSize, out bool handledChildren)
    {
        handledChildren = false;

        if (Texture == null || Texture.IsDisposed || TintColor.A == 0)
            return;

        Vector2 finalPos = drawPosition;
        Vector2 finalSize = drawSize;

        if (PreserveAspectRatio && Texture.Width > 0 && Texture.Height > 0 && drawSize.X > 0 && drawSize.Y > 0)
        {
            float scale = MathF.Min(drawSize.X / Texture.Width, drawSize.Y / Texture.Height);
            finalSize = new Vector2(Texture.Width * scale, Texture.Height * scale);
            finalPos = drawPosition + (drawSize - finalSize) * 0.5f;
        }

        context.DrawTexture(Texture, finalPos, finalSize, TintColor);
    }
}