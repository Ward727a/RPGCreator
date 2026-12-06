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

using System.Drawing;
using FontStashSharp.Interfaces;
using Microsoft.Xna.Framework.Graphics;
using VertexPositionColorTexture = Microsoft.Xna.Framework.Graphics.VertexPositionColorTexture;
using XnaColor = Microsoft.Xna.Framework.Color;
using XnaRect = Microsoft.Xna.Framework.Rectangle;
using XnaVec2 = Microsoft.Xna.Framework.Vector2;

namespace RPGCreator.RuntimeLib.GameUI;

public sealed class FnaTexture2DManager(GraphicsDevice graphicsDevice) : ITexture2DManager
{
    public object CreateTexture(int width, int height)
        => new Texture2D(graphicsDevice, width, height);

    public Point GetTextureSize(object texture)
    {
        var tex = (Texture2D)texture;
        return new Point(tex.Width, tex.Height);
    }

    public void SetTextureData(object texture, System.Drawing.Rectangle bounds, byte[] data)
    {
        var tex = (Texture2D)texture;
        tex.SetData(0, new XnaRect(bounds.X, bounds.Y, bounds.Width, bounds.Height), data, 0, bounds.Width * bounds.Height * 4);
    }
}

public sealed class FnaFontStashRenderer(SpriteBatch spriteBatch) : IFontStashRenderer2
{

    public ITexture2DManager TextureManager { get; } = new FnaTexture2DManager(spriteBatch.GraphicsDevice);
    
    public void DrawQuad(object texture, ref FontStashSharp.Interfaces.VertexPositionColorTexture topLeft, ref FontStashSharp.Interfaces.VertexPositionColorTexture topRight,
        ref FontStashSharp.Interfaces.VertexPositionColorTexture bottomLeft, ref FontStashSharp.Interfaces.VertexPositionColorTexture bottomRight)
    {
        
        var tex = (Texture2D)texture;
        var pos = new XnaVec2(topLeft.Position.X, topLeft.Position.Y);
        var size = new XnaVec2(bottomRight.Position.X - topLeft.Position.X, bottomRight.Position.Y - topLeft.Position.Y);
        var srcRect = new XnaRect(
            (int)MathF.Round(topLeft.TextureCoordinate.X * tex.Width),
            (int)MathF.Round(topLeft.TextureCoordinate.Y * tex.Height),
            (int)MathF.Round((bottomRight.TextureCoordinate.X - topLeft.TextureCoordinate.X) * tex.Width),
            (int)MathF.Round((bottomRight.TextureCoordinate.Y - topLeft.TextureCoordinate.Y) * tex.Height));


        var col = new XnaColor(topLeft.Color.R, topLeft.Color.G, topLeft.Color.B, topLeft.Color.A);
        
        var destRect = new XnaRect(
            (int)MathF.Round(pos.X),
            (int)MathF.Round(pos.Y),
            (int)MathF.Round(size.X),
            (int)MathF.Round(size.Y));

        spriteBatch.Draw(tex, destRect, srcRect, col);
    }

}