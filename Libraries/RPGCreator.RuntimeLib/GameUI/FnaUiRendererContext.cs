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

using FontStashSharp;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Types;
using Color = RPGCreator.Shared.Types.Color;
using Matrix3x2 = System.Numerics.Matrix3x2;
using Vector2 = System.Numerics.Vector2;
using XnaColor = Microsoft.Xna.Framework.Color;
using XnaRect = Microsoft.Xna.Framework.Rectangle;
using XnaVec2 = Microsoft.Xna.Framework.Vector2;

namespace RPGCreator.RuntimeLib.GameUI;

public class FnaUiRendererContext : IUiRendererContext, IDisposable
{
    private readonly SpriteBatch _spriteBatch;
    private readonly FnaFontStashRenderer _fontRenderer;
    private readonly Texture2D _pixel;
    private readonly Stack<Matrix3x2> _transformStack = new();
    private readonly Stack<XnaRect> _clipStack = new();
    private bool _isBatchActive;
    private readonly RpgFont _defaultFont;
    private readonly RasterizerState _scissorRasterizer = new()
    {
        CullMode = CullMode.CullCounterClockwiseFace,
        ScissorTestEnable = true
    };
    private XnaRect _initialScissorRect;

    public FnaUiRendererContext(SpriteBatch spriteBatch, IFontService fontService)
    {
        _spriteBatch = spriteBatch;
        _fontRenderer = new FnaFontStashRenderer(spriteBatch);
        _defaultFont = fontService.GetFont("Arial").Value as RpgFont;
        _pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        _pixel.SetData([XnaColor.White]);
        _pixel.Name = "FnaUiRendererPixel";
    }

    public void Begin()
    {
        _transformStack.Clear();
        _clipStack.Clear();
        _initialScissorRect = _spriteBatch.GraphicsDevice.Viewport.Bounds;
        _spriteBatch.GraphicsDevice.ScissorRectangle = _initialScissorRect;

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            _scissorRasterizer);
        _isBatchActive = true;
    }

    public void Execute()
    {
        if (_isBatchActive)
        {
            _spriteBatch.End();
            _isBatchActive = false;
        }
    }

    public int PushClip(Rect clippingRect)
    {
        var pos = TransformPoint(clippingRect.Position);
        var requested = new XnaRect((int)pos.X, (int)pos.Y, Math.Max(0, (int)clippingRect.Width), Math.Max(0, (int)clippingRect.Height));

        var currentClip = _clipStack.TryPeek(out var parentClip) ? parentClip : _initialScissorRect;
        var intersected = XnaRect.Intersect(currentClip, requested);

        _clipStack.Push(intersected);
        ApplyScissorRectangle(intersected);
        return _clipStack.Count;
    }

    public void PopClip(int clipId)
    {
        if (_clipStack.Count > 0)
            _clipStack.Pop();

        var restored = _clipStack.TryPeek(out var parentClip) ? parentClip : _initialScissorRect;
        ApplyScissorRectangle(restored);
    }
    
    private void ApplyScissorRectangle(XnaRect scissorRect)
    {
        if (!_isBatchActive)
            return;

        _spriteBatch.End();
        var viewportBounds = _spriteBatch.GraphicsDevice.Viewport.Bounds;
        _spriteBatch.GraphicsDevice.ScissorRectangle = XnaRect.Intersect(viewportBounds, scissorRect);
        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            DepthStencilState.None,
            _scissorRasterizer);
    }

    public int PushTransform(Matrix3x2 transform)
    {
        _transformStack.Push(transform);
        return _transformStack.Count;
    }

    public void PopTransform(int transformId)
    {
        if (_transformStack.Count > 0)
            _transformStack.Pop();
    }

    public void DrawRectangle(Vector2 position, Vector2 size, Color color, float thickness = 1f, bool filled = false, float aaSize = 0f, float cornerRadius = 0f)
    {
        var pos = TransformPoint(position);
        var xnaColor = ToXnaColor(color);
        var rect = new XnaRect((int)pos.X, (int)pos.Y, (int)size.X, (int)size.Y);

        if (filled)
        {
            _spriteBatch.Draw(_pixel, rect, xnaColor);
            return;
        }

        int t = Math.Max(1, (int)thickness);
        _spriteBatch.Draw(_pixel, new XnaRect(rect.X, rect.Y, rect.Width, t), xnaColor);
        _spriteBatch.Draw(_pixel, new XnaRect(rect.X, rect.Bottom - t, rect.Width, t), xnaColor);
        _spriteBatch.Draw(_pixel, new XnaRect(rect.X, rect.Y, t, rect.Height), xnaColor);
        _spriteBatch.Draw(_pixel, new XnaRect(rect.Right - t, rect.Y, t, rect.Height), xnaColor);
    }

    public void DrawLine(Vector2 start, Vector2 end, Color color, float thickness = 1f)
    {
        var p1 = TransformPoint(start);
        var p2 = TransformPoint(end);
        var diff = p2 - p1;
        float length = diff.Length();
        float angle = MathF.Atan2(diff.Y, diff.X);

        _spriteBatch.Draw(
            _pixel,
            new XnaVec2(p1.X, p1.Y),
            null,
            ToXnaColor(color),
            angle,
            XnaVec2.Zero,
            new XnaVec2(length, Math.Max(1f, thickness)),
            SpriteEffects.None,
            0f);
    }

    public void DrawTexture(Texture2D texture, Vector2 position, Vector2 size, Color? tintColor = null, Rect? sourceRect = null)
    {
        if (texture == null || texture.IsDisposed)
            return;

        var pos = TransformPoint(position);
        var destRect = new XnaRect((int)pos.X, (int)pos.Y, (int)size.X, (int)size.Y);
        var xnaColor = ToXnaColor(tintColor ?? Color.White);

        XnaRect? src = sourceRect.HasValue
            ? new XnaRect(
                (int)sourceRect.Value.X,
                (int)sourceRect.Value.Y,
                (int)sourceRect.Value.Width,
                (int)sourceRect.Value.Height)
            : null;

        _spriteBatch.Draw(texture, destRect, src, xnaColor);
    }

    public void DrawCircle(Vector2 center, float radius, Color color, float thickness = 1f, float aaSize = 1.5f, bool filled = false)
    {
        DrawRectangle(center - new Vector2(radius), new Vector2(radius * 2f), color, thickness, filled);
    }

    public void DrawText(object textLayout, Vector2 position, Color? color = null)
    {
        DrawText(textLayout.ToString() ?? string.Empty, position, color);
    }

    public void DrawText(string text, Vector2 position, Color? color = null, int fontSize = 16, object? font = null)
    {
        if (string.IsNullOrEmpty(text))
            return;

        var pos = TransformPoint(position);
        var xnaColor = ToXnaColor(color ?? Color.White);

        if (font is RpgFont rpgFont)
        {
            rpgFont.InternalFont.DrawText(_fontRenderer, text, pos, FSColor.FromNonPremultiplied(xnaColor.R, xnaColor.G, xnaColor.B, xnaColor.A));
        }
        else if (font is SpriteFontBase spriteFontBase)
        {
            spriteFontBase.DrawText(_fontRenderer, text, pos, FSColor.FromNonPremultiplied(xnaColor.R, xnaColor.G, xnaColor.B, xnaColor.A));
        }else if (_defaultFont != null)
        {
            _defaultFont.InternalFont.DrawText(_fontRenderer, text, pos, FSColor.FromNonPremultiplied(xnaColor.R, xnaColor.G, xnaColor.B, xnaColor.A));
        }
    }

    private Vector2 TransformPoint(Vector2 pt)
    {
        return _transformStack.TryPeek(out var mat) ? Vector2.Transform(pt, mat) : pt;
    }

    private static XnaColor ToXnaColor(Color c) => new(c.R, c.G, c.B, c.A);

    public void Dispose()
    {
        _pixel.Dispose();
    }
}