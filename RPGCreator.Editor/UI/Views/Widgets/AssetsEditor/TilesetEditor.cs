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
using System.Numerics;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.Assets.Tileset;
using RPGCreator.SDK.Modules.Editor.Ui;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;

public record TilesetEditorArg(TilesetDefinition TilesetToEdit);

public class TilesetEditor(
    IEditorViewContext viewContext,
    EditorViewDefinition definition,
    TilesetEditorController controller)
    : ComplexEditorUiWindowBase<TilesetEditorController>(viewContext, definition, controller)
{
    private ResourceSelector? _resourceSelectorView;

    public override void OnActivate(object? args)
    {
        if (args is TilesetEditorArg arg)
        {
            Controller.LoadTileset(arg.TilesetToEdit);
        }
        else
        {
            Controller.BlockOpen();
            ImNotify.Show("Error: Invalid argument",
                "Error when trying to activate the Tileset Editor:\n" +
                "- The argument provided is not of type TilesetEditorArg.",
                NotifyType.Error,
                5f);
        }
    }

    protected override void OnOpened()
    {
        if (Controller.CanOpen)
            ImGui.OpenPopup("###tileset_editor");
    }

    protected override void OnClosed()
    {
        Controller.CleanupTexture();
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        ImGui.SetNextWindowSize(new Vector2(1120, 680), ImGuiCond.FirstUseEver);
        if (!ImGui.Begin($"Edit Tileset: {Controller.State.TilesetOriginalName}###tileset_editor", ref IsOpenInternal, Controller.GetFlags()))
            return;

        _resourceSelectorView?.Draw();

        float footerHeight = ImGui.GetFrameHeightWithSpacing() + 8f;
        if (ImGui.BeginTable("##TilesetEditorMainLayout", 3, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable, new Vector2(0, -footerHeight)))
        {
            ImGui.TableSetupColumn("Properties", ImGuiTableColumnFlags.WidthFixed, 250f);
            ImGui.TableSetupColumn("Tileset Sheet", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Tile Collision Inspector", ImGuiTableColumnFlags.WidthFixed, 320f);

            ImGui.TableNextColumn();
            DrawLeftPropertiesPanel();

            ImGui.TableNextColumn();
            DrawCenterTilesetSheetCanvas();

            ImGui.TableNextColumn();
            DrawRightTileCollisionInspector();

            ImGui.EndTable();
        }

        ImGui.Separator();
        DrawBottomFooter();

        ImGui.End();
    }

    private void DrawLeftPropertiesPanel()
    {
        ImGui.SeparatorText("General Settings");

        ImGui.TextUnformatted("Tileset Name");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputText("##TilesetName", ref Controller.State.TilesetName, 255))
            Controller.SetShouldSave();

        ImGui.Spacing();
        ImGui.TextUnformatted("Tile Size (px)");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputInt2("##TilesetTileSize", ref Controller.State.TilesetTileSize[0]))
        {
            Controller.State.TilesetTileSize[0] = Math.Max(1, Controller.State.TilesetTileSize[0]);
            Controller.State.TilesetTileSize[1] = Math.Max(1, Controller.State.TilesetTileSize[1]);
            Controller.SetShouldSave();
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("Texture");
        if (ImGui.Button("Change Texture...", new Vector2(-1, 0)))
        {
            OpenResourceSelector();
        }
        ImGui.TextDisabled($"Size: {Controller.State.TilesetImageSize.X}x{Controller.State.TilesetImageSize.Y} ({Controller.Columns}x{Controller.Rows} tiles)");

        ImGui.Spacing();
        ImGui.SeparatorText("Sheet Interaction Mode");

        bool isSelect = Controller.State.ToolMode == TilesetCanvasToolMode.SelectTile;
        if (ImGui.RadioButton("Select & Inspect Tile", isSelect))
            Controller.State.ToolMode = TilesetCanvasToolMode.SelectTile;

        bool isQuickPaint = Controller.State.ToolMode == TilesetCanvasToolMode.QuickPaintFull;
        if (ImGui.RadioButton("Quick Paint Full Tile", isQuickPaint))
            Controller.State.ToolMode = TilesetCanvasToolMode.QuickPaintFull;

        if (isQuickPaint)
        {
            ImGui.TextDisabled("• Left-Click/Drag: Set Full Collision\n• Right-Click/Drag: Clear Collision");
        }
        else
        {
            ImGui.TextDisabled("• Left-Click: Select tile to edit its\n  exact rectangles on the right.");
        }

        ImGui.Spacing();
        ImGui.SeparatorText("Canvas View");
        ImGui.Checkbox("Show Tile Grid", ref Controller.State.ShowGrid);
        ImGui.Checkbox("Show Collision Overlay", ref Controller.State.ShowCollisionsOverlay);
        ImGui.SetNextItemWidth(-1);
        ImGui.SliderFloat("##SheetZoom", ref Controller.State.SheetZoom, 0.5f, 8.0f, "Zoom: %.1fx");
        if (ImGui.Button("Reset View", new Vector2(-1, 0)))
        {
            Controller.State.SheetZoom = 2.0f;
            Controller.State.SheetPan = new Vector2(16f, 16f);
        }
    }

    private void DrawCenterTilesetSheetCanvas()
    {
        ImGui.BeginChild("##TilesetSheetCanvas", Vector2.Zero, ImGuiChildFlags.Borders, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

        Vector2 canvasPos = ImGui.GetCursorScreenPos();
        Vector2 canvasSize = ImGui.GetContentRegionAvail();
        ImGui.InvisibleButton("##SheetCanvasBtn", canvasSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);

        bool isHovered = ImGui.IsItemHovered();
        var io = ImGui.GetIO();
        var drawList = ImGui.GetWindowDrawList();

        drawList.PushClipRect(canvasPos, canvasPos + canvasSize, true);
        drawList.AddRectFilled(canvasPos, canvasPos + canvasSize, ImGui.GetColorU32(new Vector4(0.11f, 0.11f, 0.13f, 1f)));

        // Zoom with mouse wheel around cursor
        if (isHovered && MathF.Abs(io.MouseWheel) > 0.001f)
        {
            float oldZoom = Controller.State.SheetZoom;
            float newZoom = Math.Clamp(oldZoom * (1.0f + io.MouseWheel * 0.15f), 0.5f, 8.0f);
            Vector2 mouseRel = io.MousePos - canvasPos - Controller.State.SheetPan;
            Controller.State.SheetPan -= mouseRel * (newZoom / oldZoom - 1.0f);
            Controller.State.SheetZoom = newZoom;
        }

        // Pan with Middle Mouse (or Right Mouse when in SelectTile mode)
        bool panDrag = ImGui.IsMouseDragging(ImGuiMouseButton.Middle) ||
                       (Controller.State.ToolMode == TilesetCanvasToolMode.SelectTile && ImGui.IsMouseDragging(ImGuiMouseButton.Right));
        if (isHovered && panDrag)
        {
            Controller.State.SheetPan += io.MouseDelta;
        }

        if (Controller.State.TilesetTexture.HasValue && Controller.State.TilesetImageSize.X > 0 && Controller.State.TilesetImageSize.Y > 0)
        {
            float zoom = Controller.State.SheetZoom;
            Vector2 sheetMin = canvasPos + Controller.State.SheetPan;
            Vector2 sheetSize = new Vector2(Controller.State.TilesetImageSize.X * zoom, Controller.State.TilesetImageSize.Y * zoom);
            Vector2 sheetMax = sheetMin + sheetSize;

            // Background behind texture
            drawList.AddRectFilled(sheetMin, sheetMax, ImGui.GetColorU32(new Vector4(0.18f, 0.18f, 0.22f, 1f)));
            drawList.AddImage(Controller.State.TilesetTexture.Value, sheetMin, sheetMax);

            int tw = Controller.TileWidth;
            int th = Controller.TileHeight;
            int cols = Controller.Columns;
            int rows = Controller.Rows;

            // Grid lines
            if (Controller.State.ShowGrid)
            {
                uint gridCol = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.18f));
                for (int c = 0; c <= cols; c++)
                {
                    float x = sheetMin.X + c * tw * zoom;
                    drawList.AddLine(new Vector2(x, sheetMin.Y), new Vector2(x, sheetMax.Y), gridCol);
                }
                for (int r = 0; r <= rows; r++)
                {
                    float y = sheetMin.Y + r * th * zoom;
                    drawList.AddLine(new Vector2(sheetMin.X, y), new Vector2(sheetMax.X, y), gridCol);
                }
            }

            // Collision rectangles overlay across the whole tileset
            if (Controller.State.ShowCollisionsOverlay)
            {
                uint fillCol = ImGui.GetColorU32(new Vector4(0.95f, 0.22f, 0.22f, 0.42f));
                uint borderCol = ImGui.GetColorU32(new Vector4(1.0f, 0.35f, 0.35f, 0.90f));

                foreach (var (tileIdx, rects) in Controller.State.WorkingCollisions)
                {
                    if (tileIdx < 0 || tileIdx >= cols * rows) continue;
                    int col = tileIdx % cols;
                    int row = tileIdx / cols;
                    Vector2 tileOrigin = sheetMin + new Vector2(col * tw * zoom, row * th * zoom);

                    for (int i = 0; i < rects.Count; i++)
                    {
                        var r = rects[i];
                        Vector2 rMin = tileOrigin + new Vector2(r.X * zoom, r.Y * zoom);
                        Vector2 rMax = rMin + new Vector2(r.Width * zoom, r.Height * zoom);
                        drawList.AddRectFilled(rMin, rMax, fillCol);
                        drawList.AddRect(rMin, rMax, borderCol, 0f, ImDrawFlags.None, 1.0f);
                    }
                }
            }

            // Highlight selected tile
            if (Controller.State.SelectedTileIndex >= 0 && Controller.State.SelectedTileIndex < cols * rows)
            {
                int selCol = Controller.State.SelectedTileIndex % cols;
                int selRow = Controller.State.SelectedTileIndex / cols;
                Vector2 selMin = sheetMin + new Vector2(selCol * tw * zoom, selRow * th * zoom);
                Vector2 selMax = selMin + new Vector2(tw * zoom, th * zoom);
                drawList.AddRect(selMin, selMax, ImGui.GetColorU32(new Vector4(1f, 0.85f, 0.1f, 1f)), 0f, ImDrawFlags.None, 2.0f);
            }

            // Mouse interaction on hovered tile
            if (isHovered)
            {
                Vector2 localMouse = (io.MousePos - sheetMin) / zoom;
                int hoverCol = (int)MathF.Floor(localMouse.X / tw);
                int hoverRow = (int)MathF.Floor(localMouse.Y / th);

                if (hoverCol >= 0 && hoverCol < cols && hoverRow >= 0 && hoverRow < rows)
                {
                    int hoverIdx = hoverRow * cols + hoverCol;
                    Vector2 hMin = sheetMin + new Vector2(hoverCol * tw * zoom, hoverRow * th * zoom);
                    Vector2 hMax = hMin + new Vector2(tw * zoom, th * zoom);
                    drawList.AddRect(hMin, hMax, ImGui.GetColorU32(new Vector4(0.3f, 0.8f, 1f, 0.8f)), 0f, ImDrawFlags.None, 1.5f);

                    if (Controller.State.ToolMode == TilesetCanvasToolMode.SelectTile)
                    {
                        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                        {
                            Controller.State.SelectedTileIndex = hoverIdx;
                            Controller.State.SelectedRectIndex = -1;
                        }
                    }
                    else if (Controller.State.ToolMode == TilesetCanvasToolMode.QuickPaintFull)
                    {
                        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
                        {
                            Controller.State.SelectedTileIndex = hoverIdx;
                            Controller.SetSingleTilePreset(hoverIdx, new Rectangle(0, 0, tw, th));
                        }
                        else if (ImGui.IsMouseDown(ImGuiMouseButton.Right))
                        {
                            Controller.State.SelectedTileIndex = hoverIdx;
                            Controller.ClearTileCollisions(hoverIdx);
                        }
                    }
                }
            }
        }

        drawList.PopClipRect();
        ImGui.EndChild();
    }

    private void DrawRightTileCollisionInspector()
    {
        int tileIdx = Controller.State.SelectedTileIndex;
        int cols = Controller.Columns;
        int col = tileIdx % cols;
        int row = tileIdx / cols;
        int tw = Controller.TileWidth;
        int th = Controller.TileHeight;

        ImGui.SeparatorText($"Tile #{tileIdx} (Col {col}, Row {row})");

        // 1. Zoomed Single-Tile Interactive Canvas
        const float previewBoxSize = 224f;
        float availW = ImGui.GetContentRegionAvail().X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (availW - previewBoxSize) * 0.5f));

        Vector2 previewOrigin = ImGui.GetCursorScreenPos();
        Vector2 previewSize = new Vector2(previewBoxSize, previewBoxSize);
        ImGui.InvisibleButton("##SingleTilePreviewCanvas", previewSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);

        bool previewHovered = ImGui.IsItemHovered();
        bool previewActive = ImGui.IsItemActive();
        var drawList = ImGui.GetWindowDrawList();
        var io = ImGui.GetIO();

        drawList.AddRectFilled(previewOrigin, previewOrigin + previewSize, ImGui.GetColorU32(new Vector4(0.14f, 0.14f, 0.17f, 1f)));

        float scaleX = previewBoxSize / tw;
        float scaleY = previewBoxSize / th;

        if (Controller.State.TilesetTexture.HasValue && Controller.State.TilesetImageSize.X > 0 && Controller.State.TilesetImageSize.Y > 0)
        {
            Vector2 uv0 = new Vector2((float)(col * tw) / Controller.State.TilesetImageSize.X, (float)(row * th) / Controller.State.TilesetImageSize.Y);
            Vector2 uv1 = new Vector2((float)((col + 1) * tw) / Controller.State.TilesetImageSize.X, (float)((row + 1) * th) / Controller.State.TilesetImageSize.Y);
            drawList.AddImage(Controller.State.TilesetTexture.Value, previewOrigin, previewOrigin + previewSize, uv0, uv1);
        }

        // Sub-pixel grid inside the zoomed tile
        uint subGridCol = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.10f));
        for (int x = 1; x < tw; x++)
        {
            float px = previewOrigin.X + x * scaleX;
            drawList.AddLine(new Vector2(px, previewOrigin.Y), new Vector2(px, previewOrigin.Y + previewBoxSize), subGridCol);
        }
        for (int y = 1; y < th; y++)
        {
            float py = previewOrigin.Y + y * scaleY;
            drawList.AddLine(new Vector2(previewOrigin.X, py), new Vector2(previewOrigin.X + previewBoxSize, py), subGridCol);
        }

        var rects = Controller.GetTileRects(tileIdx);
        if (rects != null)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                bool isSel = i == Controller.State.SelectedRectIndex;
                Vector2 rMin = previewOrigin + new Vector2(r.X * scaleX, r.Y * scaleY);
                Vector2 rMax = rMin + new Vector2(r.Width * scaleX, r.Height * scaleY);

                uint fill = isSel
                    ? ImGui.GetColorU32(new Vector4(1.0f, 0.35f, 0.15f, 0.55f))
                    : ImGui.GetColorU32(new Vector4(0.90f, 0.20f, 0.20f, 0.40f));
                uint border = isSel
                    ? ImGui.GetColorU32(new Vector4(1.0f, 0.90f, 0.20f, 1.0f))
                    : ImGui.GetColorU32(new Vector4(1.0f, 0.30f, 0.30f, 0.95f));

                drawList.AddRectFilled(rMin, rMax, fill);
                drawList.AddRect(rMin, rMax, border, 0f, ImDrawFlags.None, isSel ? 2.0f : 1.0f);
            }
        }

        drawList.AddRect(previewOrigin, previewOrigin + previewSize, ImGui.GetColorU32(new Vector4(0.5f, 0.5f, 0.55f, 1f)));

        // Handle Mouse Dragging inside Zoomed Tile Preview to create/move/resize rectangles!
        HandleZoomedTileMouseInput(tileIdx, previewOrigin, scaleX, scaleY, tw, th, previewHovered, previewActive, io);

        ImGui.TextDisabled("Drag in preview to create/resize boxes.");
        ImGui.Spacing();

        // 2. Quick Presets
        ImGui.SeparatorText("Quick Presets");
        if (ImGui.Button("Full Tile", new Vector2(95, 0)))
            Controller.SetSingleTilePreset(tileIdx, new Rectangle(0, 0, tw, th));
        ImGui.SameLine();
        if (ImGui.Button("+ Add Box", new Vector2(95, 0)))
            Controller.AddTileRect(tileIdx, new Rectangle(tw / 4, th / 4, Math.Max(1, tw / 2), Math.Max(1, th / 2)));
        ImGui.SameLine();
        if (ImGui.Button("Clear", ImGuiExt.ButtonType.Error))
            Controller.ClearTileCollisions(tileIdx);

        if (ImGui.Button("Top 1/2", new Vector2(70, 0)))
            Controller.SetSingleTilePreset(tileIdx, new Rectangle(0, 0, tw, Math.Max(1, th / 2)));
        ImGui.SameLine();
        if (ImGui.Button("Bot 1/2", new Vector2(70, 0)))
            Controller.SetSingleTilePreset(tileIdx, new Rectangle(0, th / 2, tw, Math.Max(1, th - th / 2)));
        ImGui.SameLine();
        if (ImGui.Button("Left 1/2", new Vector2(70, 0)))
            Controller.SetSingleTilePreset(tileIdx, new Rectangle(0, 0, Math.Max(1, tw / 2), th));
        ImGui.SameLine();
        if (ImGui.Button("Right 1/2", new Vector2(70, 0)))
            Controller.SetSingleTilePreset(tileIdx, new Rectangle(tw / 2, 0, Math.Max(1, tw - tw / 2), th));

        ImGui.Spacing();

        // 3. Exact Numeric List of Rectangles for this Tile
        ImGui.SeparatorText($"Collision Boxes ({rects?.Count ?? 0})");
        ImGui.BeginChild("##TileRectsListScroll", Vector2.Zero);

        if (rects == null || rects.Count == 0)
        {
            ImGui.TextDisabled("No collision boxes on this tile (Passable).");
        }
        else
        {
            for (int i = 0; i < rects.Count; i++)
            {
                ImGui.PushID(i);
                var r = rects[i];
                bool isSel = Controller.State.SelectedRectIndex == i;

                if (ImGui.Selectable($"Box #{i + 1} ({r.X}, {r.Y}, {r.Width}x{r.Height})", isSel, ImGuiSelectableFlags.AllowOverlap, new Vector2(230f, 0)))
                {
                    Controller.State.SelectedRectIndex = i;
                }

                ImGui.SameLine(250f);
                if (ImGui.SmallButton("X"))
                {
                    Controller.RemoveTileRect(tileIdx, i);
                    ImGui.PopID();
                    break;
                }

                int[] xywh = [r.X, r.Y, r.Width, r.Height];
                ImGui.SetNextItemWidth(-1);
                if (ImGui.DragInt4("##xywh", ref xywh[0], 0.25f, 0, Math.Max(tw, th)))
                {
                    Controller.State.SelectedRectIndex = i;
                    Controller.UpdateTileRect(tileIdx, i, new Rectangle(xywh[0], xywh[1], xywh[2], xywh[3]));
                }

                ImGui.Separator();
                ImGui.PopID();
            }
        }

        ImGui.EndChild();
    }

    private void HandleZoomedTileMouseInput(
        int tileIdx,
        Vector2 previewOrigin,
        float scaleX,
        float scaleY,
        int tw,
        int th,
        bool previewHovered,
        bool previewActive,
        ImGuiIOPtr io)
    {
        Vector2 localMouse = io.MousePos - previewOrigin;
        int tilePxX = Math.Clamp((int)MathF.Floor(localMouse.X / scaleX), 0, tw);
        int tilePxY = Math.Clamp((int)MathF.Floor(localMouse.Y / scaleY), 0, th);

        var rects = Controller.GetTileRects(tileIdx);

        if (previewHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            Controller.State.DragMode = TileRectDragMode.None;
            const float edgeThresholdPx = 7f;

            // Check if clicking an existing rectangle's edge or body
            if (rects != null)
            {
                for (int i = rects.Count - 1; i >= 0; i--)
                {
                    var r = rects[i];
                    float left = r.X * scaleX;
                    float right = (r.X + r.Width) * scaleX;
                    float top = r.Y * scaleY;
                    float bottom = (r.Y + r.Height) * scaleY;

                    if (localMouse.X >= left - edgeThresholdPx && localMouse.X <= right + edgeThresholdPx &&
                        localMouse.Y >= top - edgeThresholdPx && localMouse.Y <= bottom + edgeThresholdPx)
                    {
                        Controller.State.SelectedRectIndex = i;
                        Controller.State.DragStartTilePixel = new Point(tilePxX, tilePxY);
                        Controller.State.DragOriginalRect = r;

                        if (MathF.Abs(localMouse.X - left) <= edgeThresholdPx)
                            Controller.State.DragMode = TileRectDragMode.ResizeLeft;
                        else if (MathF.Abs(localMouse.X - right) <= edgeThresholdPx)
                            Controller.State.DragMode = TileRectDragMode.ResizeRight;
                        else if (MathF.Abs(localMouse.Y - top) <= edgeThresholdPx)
                            Controller.State.DragMode = TileRectDragMode.ResizeTop;
                        else if (MathF.Abs(localMouse.Y - bottom) <= edgeThresholdPx)
                            Controller.State.DragMode = TileRectDragMode.ResizeBottom;
                        else
                            Controller.State.DragMode = TileRectDragMode.Move;

                        break;
                    }
                }
            }

            // If clicked on empty space, start creating a new box!
            if (Controller.State.DragMode == TileRectDragMode.None)
            {
                int startX = Math.Clamp(tilePxX, 0, tw - 1);
                int startY = Math.Clamp(tilePxY, 0, th - 1);
                Controller.State.DragStartTilePixel = new Point(startX, startY);
                var initialRect = new Rectangle(startX, startY, 1, 1);
                Controller.AddTileRect(tileIdx, initialRect);
                Controller.State.DragOriginalRect = initialRect;
                Controller.State.DragMode = TileRectDragMode.CreateNew;
            }
        }

        if (previewActive && ImGui.IsMouseDown(ImGuiMouseButton.Left) &&
            Controller.State.DragMode != TileRectDragMode.None &&
            Controller.State.SelectedRectIndex >= 0)
        {
            var orig = Controller.State.DragOriginalRect;
            int dx = tilePxX - Controller.State.DragStartTilePixel.X;
            int dy = tilePxY - Controller.State.DragStartTilePixel.Y;

            Rectangle updated = orig;
            switch (Controller.State.DragMode)
            {
                case TileRectDragMode.CreateNew:
                    int minX = Math.Min(Controller.State.DragStartTilePixel.X, Math.Clamp(tilePxX, 0, tw - 1));
                    int minY = Math.Min(Controller.State.DragStartTilePixel.Y, Math.Clamp(tilePxY, 0, th - 1));
                    int maxX = Math.Max(Controller.State.DragStartTilePixel.X + 1, Math.Clamp(tilePxX + 1, 1, tw));
                    int maxY = Math.Max(Controller.State.DragStartTilePixel.Y + 1, Math.Clamp(tilePxY + 1, 1, th));
                    updated = new Rectangle(minX, minY, maxX - minX, maxY - minY);
                    break;

                case TileRectDragMode.Move:
                    int nx = Math.Clamp(orig.X + dx, 0, tw - orig.Width);
                    int ny = Math.Clamp(orig.Y + dy, 0, th - orig.Height);
                    updated = new Rectangle(nx, ny, orig.Width, orig.Height);
                    break;

                case TileRectDragMode.ResizeLeft:
                    int newLeft = Math.Clamp(orig.X + dx, 0, orig.Right - 1);
                    updated = new Rectangle(newLeft, orig.Y, orig.Right - newLeft, orig.Height);
                    break;

                case TileRectDragMode.ResizeRight:
                    int newRight = Math.Clamp(orig.Right + dx, orig.X + 1, tw);
                    updated = new Rectangle(orig.X, orig.Y, newRight - orig.X, orig.Height);
                    break;

                case TileRectDragMode.ResizeTop:
                    int newTop = Math.Clamp(orig.Y + dy, 0, orig.Bottom - 1);
                    updated = new Rectangle(orig.X, newTop, orig.Width, orig.Bottom - newTop);
                    break;

                case TileRectDragMode.ResizeBottom:
                    int newBottom = Math.Clamp(orig.Bottom + dy, orig.Y + 1, th);
                    updated = new Rectangle(orig.X, orig.Y, orig.Width, newBottom - orig.Y);
                    break;
            }

            Controller.UpdateTileRect(tileIdx, Controller.State.SelectedRectIndex, updated);
        }

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            Controller.State.DragMode = TileRectDragMode.None;
        }
    }

    private void DrawBottomFooter()
    {
        bool canSave = Controller.CanSave();
        ImGui.BeginDisabled(!canSave);
        if (ImGui.Button("Save Tileset", new Vector2(140, 0)))
        {
            Controller.Save();
            ImGui.CloseCurrentPopup();
        }
        ImGui.EndDisabled();

        if (!canSave)
        {
            ImGui.SetItemTooltip("Name, image path and tile size (> 0) must be set.");
        }

        ImGui.SameLine();
        if (ImGui.Button("Cancel", new Vector2(100, 0)))
        {
            ImGui.CloseCurrentPopup();
        }
    }

    private void OpenResourceSelector()
    {
        if (_resourceSelectorView == null)
        {
            GlobalRouter.ActivateView("rpgc://views/resource_selector", Controller.ResourceSelectorArguments)
                .OnSuccess(view => { _resourceSelectorView = view as ResourceSelector; });
        }

        ImGui.OpenPopup("###resource_selector");
    }
}