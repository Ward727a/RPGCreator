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

using Arch.Buffer;
using Arch.Core;
using Arch.Core.Extensions;
using Fluxor;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ECS.Components;
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.RuntimeLib.ECS.Components;
using RPGCreator.SDK.Assets.Tileset;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Services.Map;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/collision_layer",
    "Map & Tileset Collisions",
    ISceneSimulation.SystemPhase.Rendering,
    "Builds the map collision grid from tilesets and collision layers so walls and obstacles block movement.",
    "Physics & Collisions",
    isCore: true,
    disableWarning: "If disabled, walls and obstacles will no longer block the player or NPCs, and collision overlays won't show in the editor.")]
public class CollisionLayerSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    ISceneManager sceneManager,
    GraphicsDevice graphicsDevice,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private readonly QueryDescription _worldEntityQuery =
        new QueryDescription().WithAll<WorldEntityFlag>();

    private Texture2D _whitePixel = null!;

    public override void Initialize()
    {
        _whitePixel = new Texture2D(graphicsDevice, 1, 1);
        _whitePixel.SetData([Color.White]);
        _whitePixel.Name = "CollisionLayerWhitePixel";
    }

    public override void Update(in double t)
    {
        Entity worldEntity = Entity.Null;
        World.Query(in _worldEntityQuery, entity => worldEntity = entity);
        if (worldEntity == Entity.Null || !World.IsAlive(worldEntity))
            return;

        if (!worldEntity.Has<MapCollisionGridComponent>())
        {
            worldEntity.Add(new MapCollisionGridComponent { LastBuiltHash = -1 });
        }

        ref var grid = ref worldEntity.Get<MapCollisionGridComponent>();

        // Rebuild the collision grid only when needed (once in Player, or when painting in Editor)
        int currentHash = ComputeLayersStateHash();
        if (grid.LastBuiltHash != currentHash)
        {
            RebuildCollisionGrid(worldEntity, ref grid, currentHash);
        }

        // Only draw visual overlay in the Editor when a CollisionLayer is visible
        if ((engineState.Value.Mode & EngineModeFlags.Editor) == 0)
            return;

        DrawEditorOverlay(in grid);
    }

    private int ComputeLayersStateHash()
    {
        var hash = new HashCode();
        var layers = sceneManager.ActiveLayers;
        hash.Add(layers.Count);

        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i] is AutoTileLayer atLayer && atLayer.LayerEntity != Entity.Null && World.IsAlive(atLayer.LayerEntity))
            {
                hash.Add(atLayer.LayerEntity.Get<AutoTileLayerComponent>().LastRenderedVersion);
            }
        }

        // In Editor mode, rebuild every frame a CollisionLayer is visible so brush strokes appear immediately
        if ((engineState.Value.Mode & EngineModeFlags.Editor) != 0)
        {
            for (int i = 0; i < layers.Count; i++)
            {
                if (layers[i] is CollisionLayer && layers[i].IsVisible)
                    return Environment.TickCount;
            }
        }

        return hash.ToHashCode();
    }

    private void RebuildCollisionGrid(Entity worldEntity, ref MapCollisionGridComponent grid, int newHash)
    {
        var layers = sceneManager.ActiveLayers;
        if (layers.Count == 0) return;

        int width = layers[0].LayerDefinition.Size.X;
        int height = layers[0].LayerDefinition.Size.Y;
        const int cellSize = 32;
        int totalCells = width * height;

        if (grid.CellRects == null || grid.CellRects.Length != totalCells)
        {
            grid.CellRects = new List<Rectangle>?[totalCells];
            grid.CellOverrides = new CollisionOverrideType[totalCells];
        }
        else
        {
            Array.Clear(grid.CellOverrides, 0, totalCells);
            for (int i = 0; i < totalCells; i++)
                grid.CellRects[i]?.Clear();
        }

        grid.Width = width;
        grid.Height = height;
        grid.CellSize = cellSize;
        grid.LastBuiltHash = newHash;

        bool hasTilesetReg = worldEntity.Has<MapTilesetRegistryComponent>();
        var tilesetReg = hasTilesetReg ? worldEntity.Get<MapTilesetRegistryComponent>() : default;

        bool hasMatReg = worldEntity.Has<GameMaterialRegistryComponent>();
        var matReg = hasMatReg ? worldEntity.Get<GameMaterialRegistryComponent>() : default;

        // 1. Collect CollisionLayer overrides first
        for (int l = 0; l < layers.Count; l++)
        {
            if (layers[l] is not CollisionLayer colLayer || colLayer.IsPhantom) continue;
            var cells = colLayer.GetAll();
            int len = Math.Min(cells.Length, totalCells);
            for (int i = 0; i < len; i++)
            {
                if (cells[i].OverrideType != CollisionOverrideType.Default)
                    grid.CellOverrides[i] = cells[i].OverrideType;
            }
        }

        // Apply ForceSolid cells directly
        for (int i = 0; i < totalCells; i++)
        {
            if (grid.CellOverrides[i] == CollisionOverrideType.ForceSolid)
            {
                int cx = i % width;
                int cy = i / width;
                (grid.CellRects[i] ??= []).Add(new Rectangle(cx * cellSize, cy * cellSize, cellSize, cellSize));
            }
        }

        // 2. Collect TileLayer & AutoTileLayer collisions for cells with Default override
        for (int l = 0; l < layers.Count; l++)
        {
            var mapLayer = layers[l];
            if (mapLayer.IsPhantom) continue;

            if (mapLayer is TileLayer tileLayer && hasTilesetReg)
            {
                var tiles = tileLayer.GetAll();
                int len = Math.Min(tiles.Length, totalCells);
                for (int i = 0; i < len; i++)
                {
                    if (grid.CellOverrides[i] != CollisionOverrideType.Default) continue;
                    ref readonly var tile = ref tiles[i];
                    if (!tile.IsNotEmpty) continue;

                    if (tilesetReg.Definitions.TryGetValue(tile.TilesetId, out var tsDef))
                    {
                        AddTileBoxesToCell(ref grid, i, tileLayer.GetGridPos(i), tsDef, tile.TileId, tile.Flip);
                    }
                }
            }
            else if (mapLayer is AutoTileLayer autoLayer && hasMatReg &&
                     autoLayer.LayerEntity != Entity.Null && World.IsAlive(autoLayer.LayerEntity))
            {
                var atComp = autoLayer.LayerEntity.Get<AutoTileLayerComponent>();
                int len = Math.Min(atComp.TileData.Length, totalCells);
                for (int i = 0; i < len; i++)
                {
                    if (grid.CellOverrides[i] != CollisionOverrideType.Default) continue;
                    ref readonly var tile = ref atComp.TileData[i];
                    if (!tile.IsNotEmpty) continue;

                    if (matReg.Rulesets.TryGetValue(tile.TilesetId, out var ruleset) &&
                        matReg.Definitions.TryGetValue(ruleset.TargetTileset, out var tsDef))
                    {
                        AddTileBoxesToCell(ref grid, i, autoLayer.GetGridPos(i), tsDef, tile.TileId, tile.Flip);
                    }
                }
            }
        }
    }

    private static void AddTileBoxesToCell(
        ref MapCollisionGridComponent grid,
        int cellIndex,
        Point gridPos,
        TilesetDefinition tilesetDef,
        int tileId,
        TileFlipType flip)
    {
        if (tilesetDef.CollisionRectangles == null ||
            !tilesetDef.CollisionRectangles.TryGetValue(tileId, out var rects) ||
            rects.Count == 0)
            return;

        var list = grid.CellRects[cellIndex] ??= [];
        for (int r = 0; r < rects.Count; r++)
        {
            list.Add(CollisionLayer.GetWorldCollisionRect(gridPos, tilesetDef, rects[r], flip));
        }
    }

    private void DrawEditorOverlay(in MapCollisionGridComponent grid)
    {
        bool anyCollisionLayerVisible = false;
        int overlayZ = 10000;

        foreach (var layer in sceneManager.ActiveLayers)
        {
            if (layer is CollisionLayer && layer.IsVisible)
            {
                anyCollisionLayerVisible = true;
                overlayZ = Math.Max(overlayZ, layer.ZIndex + 1000);
            }
        }

        if (!anyCollisionLayerVisible || grid.CellRects == null)
            return;

        Color autoColor = new(255, 145, 30, 115);
        Color solidColor = new(235, 50, 50, 125);
        Color passableColor = new(50, 220, 80, 125);

        int total = grid.Width * grid.Height;
        for (int i = 0; i < total; i++)
        {
            var mode = grid.CellOverrides[i];
            if (mode == CollisionOverrideType.ForcePassable)
            {
                int cx = i % grid.Width;
                int cy = i / grid.Width;
                SceneRender.SubmitSprite(
                    _whitePixel,
                    new Vector2(cx * grid.CellSize, cy * grid.CellSize),
                    new Rectangle(0, 0, grid.CellSize, grid.CellSize),
                    passableColor,
                    999999f,
                    overlayZ);
                continue;
            }

            var rects = grid.CellRects[i];
            if (rects == null) continue;
            
            Color drawCol = mode == CollisionOverrideType.ForceSolid ? solidColor : autoColor;
            for (int r = 0; r < rects.Count; r++)
            {
                var box = rects[r];
                SceneRender.SubmitSprite(
                    _whitePixel,
                    new Vector2(box.X, box.Y),
                    new Rectangle(0, 0, box.Width, box.Height),
                    drawCol,
                    999998f,
                    overlayZ);
            }
        }
    }

    public override void Dispose()
    {
        _whitePixel.Dispose();
        GC.SuppressFinalize(this);
    }
}
