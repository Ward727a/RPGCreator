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

using System;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.ActorFeatures;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.Handlers;

public sealed class ImGuiActorViewportContext : IActorViewportContext
{
    private ImDrawListPtr _drawList;
    private Vector2 _actorOriginScreen;
    private bool _isViewportHovered;
    private bool _isViewportActive;
    private ImGuiIOPtr _io;

    // Persistent drag state across frames
    private int _activeFeatureHash;
    private int _activeBoxId = -1;
    private TileRectDragMode _dragMode = TileRectDragMode.None;
    private Point _dragStartPixel;
    private Rectangle _dragOriginalRect;

    public int CurrentFeatureHash { get; set; }
    public bool IsFeatureSelected { get; set; }
    public float Zoom { get; private set; } = 4.0f;

    public void BeginFrame(
        ImDrawListPtr drawList,
        Vector2 actorOriginScreen,
        float zoom,
        bool isViewportHovered,
        bool isViewportActive,
        ImGuiIOPtr io)
    {
        _drawList = drawList;
        _actorOriginScreen = actorOriginScreen;
        Zoom = zoom;
        _isViewportHovered = isViewportHovered;
        _isViewportActive = isViewportActive;
        _io = io;

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            _dragMode = TileRectDragMode.None;
            _activeBoxId = -1;
        }
    }

    public bool DrawInteractiveBox(
        int boxId,
        ref Rectangle localBounds,
        Vector4 color,
        string? label = null,
        bool allowInteraction = true,
        bool allowResize = true)
    {
        Vector2 rMin = _actorOriginScreen + new Vector2(localBounds.X * Zoom, localBounds.Y * Zoom);
        Vector2 rMax = rMin + new Vector2(localBounds.Width * Zoom, localBounds.Height * Zoom);

        float fillAlpha = IsFeatureSelected ? 0.38f : 0.18f;
        float borderAlpha = IsFeatureSelected ? 1.0f : 0.70f;

        uint fillCol = ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, fillAlpha * color.W));
        uint borderCol = ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, borderAlpha));

        _drawList.AddRectFilled(rMin, rMax, fillCol);
        _drawList.AddRect(rMin, rMax, borderCol, 0f, ImDrawFlags.None, IsFeatureSelected ? 2.0f : 1.0f);

        if (!string.IsNullOrEmpty(label))
        {
            _drawList.AddText(rMin + new Vector2(4f, 2f), borderCol, label);
        }

        if (!allowInteraction || !IsFeatureSelected)
            return false;

        Vector2 localMouse = _io.MousePos - _actorOriginScreen;
        int pxX = (int)MathF.Floor(localMouse.X / Zoom);
        int pxY = (int)MathF.Floor(localMouse.Y / Zoom);

        if (_isViewportHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && _dragMode == TileRectDragMode.None)
        {
            float left = localBounds.X * Zoom;
            float right = (localBounds.X + localBounds.Width) * Zoom;
            float top = localBounds.Y * Zoom;
            float bottom = (localBounds.Y + localBounds.Height) * Zoom;
            const float edgePx = 7f;

            if (localMouse.X >= left - edgePx && localMouse.X <= right + edgePx &&
                localMouse.Y >= top - edgePx && localMouse.Y <= bottom + edgePx)
            {
                _activeFeatureHash = CurrentFeatureHash;
                _activeBoxId = boxId;
                _dragStartPixel = new Point(pxX, pxY);
                _dragOriginalRect = localBounds;

                if (allowResize && MathF.Abs(localMouse.X - left) <= edgePx)
                    _dragMode = TileRectDragMode.ResizeLeft;
                else if (allowResize && MathF.Abs(localMouse.X - right) <= edgePx)
                    _dragMode = TileRectDragMode.ResizeRight;
                else if (allowResize && MathF.Abs(localMouse.Y - top) <= edgePx)
                    _dragMode = TileRectDragMode.ResizeTop;
                else if (allowResize && MathF.Abs(localMouse.Y - bottom) <= edgePx)
                    _dragMode = TileRectDragMode.ResizeBottom;
                else
                    _dragMode = TileRectDragMode.Move;
            }
        }

        if (_isViewportActive &&
            ImGui.IsMouseDown(ImGuiMouseButton.Left) &&
            _dragMode != TileRectDragMode.None &&
            _activeFeatureHash == CurrentFeatureHash &&
            _activeBoxId == boxId)
        {
            var orig = _dragOriginalRect;
            int dx = pxX - _dragStartPixel.X;
            int dy = pxY - _dragStartPixel.Y;

            Rectangle updated = _dragMode switch
            {
                TileRectDragMode.Move => new Rectangle(orig.X + dx, orig.Y + dy, orig.Width, orig.Height),
                TileRectDragMode.ResizeLeft => new Rectangle(Math.Min(orig.X + dx, orig.Right - 1), orig.Y, Math.Max(1, orig.Width - dx), orig.Height),
                TileRectDragMode.ResizeRight => new Rectangle(orig.X, orig.Y, Math.Max(1, orig.Width + dx), orig.Height),
                TileRectDragMode.ResizeTop => new Rectangle(orig.X, Math.Min(orig.Y + dy, orig.Bottom - 1), orig.Width, Math.Max(1, orig.Height - dy)),
                TileRectDragMode.ResizeBottom => new Rectangle(orig.X, orig.Y, orig.Width, Math.Max(1, orig.Height + dy)),
                _ => orig
            };

            if (updated != localBounds)
            {
                localBounds = updated;
                return true;
            }
        }

        return false;
    }

    public void DrawCircle(Vector2 localCenter, float radiusPixels, Vector4 color, string? label = null)
    {
        Vector2 screenCenter = _actorOriginScreen + localCenter * Zoom;
        float screenRad = radiusPixels * Zoom;
        uint col = ImGui.GetColorU32(color);

        _drawList.AddCircle(screenCenter, screenRad, col, 32, IsFeatureSelected ? 2.0f : 1.0f);
        if (!string.IsNullOrEmpty(label))
        {
            _drawList.AddText(screenCenter + new Vector2(-screenRad + 4f, -screenRad - 16f), col, label);
        }
    }
    
    public Vector2 LocalToScreen(Vector2 localPos)
        => _actorOriginScreen + localPos * Zoom;
}
