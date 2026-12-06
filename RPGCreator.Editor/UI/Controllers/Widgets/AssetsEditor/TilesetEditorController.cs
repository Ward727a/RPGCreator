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
using System.Collections.Generic;
using Fluxor;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Views;
using RPGCreator.RuntimeLib.FNA;
using RPGCreator.SDK.Assets.Tileset;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Resources;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using SDL3;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class TilesetEditorController
{
    public readonly ResourceSelector.ResourceSelectorArguments ResourceSelectorArguments;
    public readonly TilesetEditorModel State;
    public bool CanOpen { get; private set; } = true;
    public bool ShouldSave { get; private set; }

    private readonly ImGuiRenderer _imGuiRenderer;
    private readonly IResourceManager _resourceManager;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly IAssetManager _assetManager;

    public TilesetEditorController(
        TilesetEditorModel state,
        ImGuiRenderer imGuiRenderer,
        IResourceManager resourceManager,
        GraphicsDevice graphicsDevice,
        IAssetManager assetManager)
    {
        _imGuiRenderer = imGuiRenderer;
        _resourceManager = resourceManager;
        _graphicsDevice = graphicsDevice;
        _assetManager = assetManager;
        State = state;

        ResourceSelectorArguments = new()
        {
            AllowImportFromOs = true,
            ResourceTypes = [IResourceManager.ResourceType.Image],
            OnResourceSelected = resource =>
            {
                SetTileset(resource.ResourceLocalPath);
                var metaResult = resource.GetMeta<ResourceImageMeta>(resourceManager);
                if (metaResult.IsFailure)
                {
                    Logger.Error(metaResult.Error);
                    return;
                }

                State.TilesetImageSize = metaResult.Value.ImageSize;
            }
        };
    }

    public int TileWidth => Math.Max(1, State.TilesetTileSize[0]);
    public int TileHeight => Math.Max(1, State.TilesetTileSize[1]);
    public int Columns => State.TilesetImageSize.X > 0 ? Math.Max(1, State.TilesetImageSize.X / TileWidth) : 1;
    public int Rows => State.TilesetImageSize.Y > 0 ? Math.Max(1, State.TilesetImageSize.Y / TileHeight) : 1;
    public int TotalTiles => Columns * Rows;

    public void LoadTileset(TilesetDefinition tilesetDefinition)
    {
        CanOpen = true;
        ShouldSave = false;
        State.Definition = tilesetDefinition;
        State.TilesetName = tilesetDefinition.Name;
        State.TilesetTileSize = [Math.Max(1, tilesetDefinition.TileWidth), Math.Max(1, tilesetDefinition.TileHeight)];
        State.TilesetImagePath = tilesetDefinition.TextureResourcePath;
        State.SelectedTileIndex = 0;
        State.SelectedRectIndex = -1;
        State.SheetZoom = 2.0f;
        State.SheetPan = new Vector2(16f, 16f);

        // Deep copy collision rectangles so Cancel discards unsaved edits
        State.WorkingCollisions.Clear();
        if (tilesetDefinition.CollisionRectangles != null)
        {
            foreach (var (tileIdx, rects) in tilesetDefinition.CollisionRectangles)
            {
                if (rects is { Count: > 0 })
                {
                    State.WorkingCollisions[tileIdx] = new List<Rectangle>(rects);
                }
            }
        }

        RefreshTilesetTexture();
    }

    public void RefreshTilesetTexture()
    {
        if (State.TilesetTexture != null)
        {
            var value = _imGuiRenderer.UnbindTexture(State.TilesetTexture.Value);
            value?.Texture.Dispose();
        }

        State.TilesetTexture = null;

        if (string.IsNullOrWhiteSpace(State.TilesetImagePath))
            return;

        _resourceManager.GetResource(State.TilesetImagePath)
            .OnSuccess(data =>
            {
                var texture2D = Texture2D.FromMemory(_graphicsDevice, data);
                State.TilesetImageSize = new Point(texture2D.Width, texture2D.Height);
                State.TilesetTexture = _imGuiRenderer.BindTexture(texture2D);
            })
            .OnFailure(err => { Logger.Error(err); });
    }

    public List<Rectangle>? GetTileRects(int tileIndex)
    {
        return State.WorkingCollisions.TryGetValue(tileIndex, out var list) && list.Count > 0 ? list : null;
    }

    public List<Rectangle> GetOrCreateTileRects(int tileIndex)
    {
        if (!State.WorkingCollisions.TryGetValue(tileIndex, out var list))
        {
            list = [];
            State.WorkingCollisions[tileIndex] = list;
        }
        return list;
    }

    public void SetSingleTilePreset(int tileIndex, Rectangle presetRect)
    {
        var list = GetOrCreateTileRects(tileIndex);
        list.Clear();
        list.Add(ClampRectToTile(presetRect));
        State.SelectedRectIndex = 0;
        SetShouldSave();
    }

    public void AddTileRect(int tileIndex, Rectangle rect)
    {
        var list = GetOrCreateTileRects(tileIndex);
        list.Add(ClampRectToTile(rect));
        State.SelectedRectIndex = list.Count - 1;
        SetShouldSave();
    }

    public void UpdateTileRect(int tileIndex, int rectIndex, Rectangle updatedRect)
    {
        if (!State.WorkingCollisions.TryGetValue(tileIndex, out var list))
            return;
        if (rectIndex < 0 || rectIndex >= list.Count)
            return;

        list[rectIndex] = ClampRectToTile(updatedRect);
        SetShouldSave();
    }

    public void RemoveTileRect(int tileIndex, int rectIndex)
    {
        if (!State.WorkingCollisions.TryGetValue(tileIndex, out var list))
            return;
        if (rectIndex < 0 || rectIndex >= list.Count)
            return;

        list.RemoveAt(rectIndex);
        if (list.Count == 0)
        {
            State.WorkingCollisions.Remove(tileIndex);
            State.SelectedRectIndex = -1;
        }
        else if (State.SelectedRectIndex >= list.Count)
        {
            State.SelectedRectIndex = list.Count - 1;
        }

        SetShouldSave();
    }

    public void ClearTileCollisions(int tileIndex)
    {
        if (State.WorkingCollisions.Remove(tileIndex))
        {
            if (State.SelectedTileIndex == tileIndex)
                State.SelectedRectIndex = -1;
            SetShouldSave();
        }
    }

    public Rectangle ClampRectToTile(Rectangle r)
    {
        int tw = TileWidth;
        int th = TileHeight;

        int x = Math.Clamp(r.X, 0, tw - 1);
        int y = Math.Clamp(r.Y, 0, th - 1);
        int w = Math.Clamp(r.Width, 1, tw - x);
        int h = Math.Clamp(r.Height, 1, th - y);
        return new Rectangle(x, y, w, h);
    }

    public void SetShouldSave()
    {
        ShouldSave = true;
    }

    public ImGuiWindowFlags GetFlags() => ShouldSave
        ? ImGuiWindowFlags.UnsavedDocument
        : ImGuiWindowFlags.None;

    public void BlockOpen()
    {
        CanOpen = false;
    }

    public void SetTileset(string tilesetImagePath)
    {
        State.TilesetImagePath = tilesetImagePath;
        SetShouldSave();
        RefreshTilesetTexture();
    }

    public bool CanSave()
    {
        return State.Definition != null &&
               !string.IsNullOrWhiteSpace(State.TilesetName) &&
               !string.IsNullOrWhiteSpace(State.TilesetImagePath) &&
               State.TilesetTileSize[0] > 0 &&
               State.TilesetTileSize[1] > 0;
    }

    public void Save()
    {
        if (State.Definition == null)
        {
            SDL.SDL_ShowSimpleMessageBox(SDL.SDL_MessageBoxFlags.SDL_MESSAGEBOX_ERROR,
                "ERROR - COULD NOT SAVE MODIFICATION", "Tileset definition is null!!", IntPtr.Zero);
            return;
        }

        State.Definition.Name = State.TilesetName;
        State.Definition.TextureResourcePath = State.TilesetImagePath;
        State.Definition.TileWidth = TileWidth;
        State.Definition.TileHeight = TileHeight;
        State.Definition.TilesByRow = Columns;

        // Save non-empty collision lists into the definition
        State.Definition.CollisionRectangles.Clear();
        foreach (var (tileIdx, rects) in State.WorkingCollisions)
        {
            if (rects is { Count: > 0 })
            {
                State.Definition.CollisionRectangles[tileIdx] = new List<Rectangle>(rects);
            }
        }

        _assetManager.SaveAsset(State.Definition);
        ShouldSave = false;
        ImNotify.Show("Saved!", $"Tileset '{State.Definition.Name}' saved with {State.Definition.CollisionRectangles.Count} colliding tile(s).", NotifyType.Success, 2.5f);
    }

    public void CleanupTexture()
    {
        if (State.TilesetTexture != null)
        {
            var value = _imGuiRenderer.UnbindTexture(State.TilesetTexture.Value);
            value?.Texture.Dispose();
            State.TilesetTexture = null;
        }
    }
}