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

using System.Collections.Generic;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.SDK.Assets.Tileset;
using RPGCreator.Shared.Attributes;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;

public enum TilesetCanvasToolMode
{
    SelectTile = 0,
    QuickPaintFull = 1
}

public enum TileRectDragMode
{
    None = 0,
    CreateNew,
    Move,
    ResizeLeft,
    ResizeRight,
    ResizeTop,
    ResizeBottom
}

[EditorUiModel]
public class TilesetEditorModel
{
    public TilesetDefinition? Definition;
    public string TilesetOriginalName => Definition?.Name ?? "ERROR";
    public string TilesetName = "";
    public int[] TilesetTileSize = new int[2];
    public string TilesetImagePath = "";
    public Point TilesetImageSize = Point.Zero;

    public ImTextureRef? TilesetTexture;

    /// <summary>
    /// Working copy of collision rectangles per tile index during editing.
    /// </summary>
    public Dictionary<int, List<Rectangle>> WorkingCollisions = new();

    // Sheet Canvas state
    public TilesetCanvasToolMode ToolMode = TilesetCanvasToolMode.SelectTile;
    public float SheetZoom = 2.0f;
    public Vector2 SheetPan = new(16f, 16f);
    public bool ShowGrid = true;
    public bool ShowCollisionsOverlay = true;

    // Selected Tile & Inspector state
    public int SelectedTileIndex = 0;
    public int SelectedRectIndex = -1;

    // Drag state inside the zoomed single-tile inspector
    public TileRectDragMode DragMode = TileRectDragMode.None;
    public Point DragStartTilePixel = Point.Zero;
    public Rectangle DragOriginalRect = Rectangle.Empty;
}
