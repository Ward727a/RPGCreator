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
using Arch.Core;
using Arch.Core.Extensions;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.Editor.ECS.Components;
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.ECS.Components;
using RPGCreator.RuntimeLib.MethodsExtension;
using RPGCreator.RuntimeLib.Navigation;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Services.Map;
using Point = Microsoft.Xna.Framework.Point;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;

public class NpcAiEditorWindow(
    IEditorViewContext context,
    EditorViewDefinition definition,
    NpcAiEditorController controller)
    : ComplexEditorUiWindowBase<NpcAiEditorController>(context, definition, controller)
{
    private const int TileSize = 32;

    public override void OnActivate(object? args)
    {
        Controller.RefreshActorsFromMap();
    }

    protected override void OnClosed()
    {
        Controller.CleanupTextures();
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Window)
            return;

        ImGui.SetNextWindowSize(new Vector2(1180, 700), ImGuiCond.FirstUseEver);
        if (ImGui.Begin(Name, ref IsOpenInternal))
        {
            if (Controller.SceneManager.Simulation.CurrentWorld == null)
            {
                ImGui.TextDisabled("No Map is currently loaded. Open a Map first to configure NPC AI & Patrols.");
                ImGui.End();
                return;
            }

            if (ImGui.BeginTable("##NpcAiDesignerTable", 3, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable))
            {
                ImGui.TableSetupColumn("Map Actors", ImGuiTableColumnFlags.WidthFixed, 250f);
                ImGui.TableSetupColumn("Interactive Map Preview", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("AI & Waypoint Inspector", ImGuiTableColumnFlags.WidthFixed, 330f);

                ImGui.TableNextColumn();
                DrawLeftActorsList();

                ImGui.TableNextColumn();
                DrawCenterMapPreview();

                ImGui.TableNextColumn();
                DrawRightInspector();

                ImGui.EndTable();
            }
        }
        ImGui.End();
    }

    private void DrawLeftActorsList()
    {
        if (ImGui.Button("Refresh Map Actors", new Vector2(-1, 0)))
        {
            Controller.RefreshActorsFromMap();
        }

        ImGui.Checkbox("Show Other NPC Paths (Dimmed)", ref Controller.Model.ShowAllOtherNpcPathsDimmed);
        ImGui.Checkbox("Show Map Collisions", ref Controller.Model.ShowMapCollisions);
        ImGui.SeparatorText($"Placed Actors ({Controller.Model.MapActors.Count})");

        ImGui.BeginChild("##MapActorsListScroll", Vector2.Zero);

        if (Controller.Model.MapActors.Count == 0)
        {
            ImGui.TextDisabled("No Actors placed on this map yet.\nPlace Actors on an Actor Layer first.");
        }
        else
        {
            for (int i = 0; i < Controller.Model.MapActors.Count; i++)
            {
                var entry = Controller.Model.MapActors[i];
                bool isSelected = Controller.Model.SelectedActorEntryIndex == i;

                ImGui.PushID(entry.SpawnData.InstanceId.ToString());

                string badge = entry.AiFeature != null
                    ? $"[{entry.AiFeature.Mode}]"
                    : "[No AI]";

                string label = $"{entry.Definition.Name} ({entry.SpawnData.GridPosition.X},{entry.SpawnData.GridPosition.Y}) {badge}";

                if (entry.AiFeature != null)
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.55f, 0.95f, 0.70f, 1.0f));

                if (ImGui.Selectable(label, isSelected))
                {
                    Controller.Model.SelectedActorEntryIndex = i;
                    Controller.Model.SelectedWaypointIndex = -1;
                }

                if (entry.AiFeature != null)
                    ImGui.PopStyleColor();

                ImGui.PopID();
            }
        }

        ImGui.EndChild();
    }

    private void DrawCenterMapPreview()
    {
        var selected = Controller.GetSelectedEntry();
        if (selected?.AiFeature != null)
        {
            string help = selected.AiFeature.Mode switch
            {
                NpcAiMovementMode.Patrol => "PATROL MODE: Left-Click map tile to Add/Select/Drag Waypoint | Right-Click Waypoint to Remove.",
                NpcAiMovementMode.WanderInZone => "WANDER MODE: Left-Click & Drag across map tiles to define the NPC's Wander Zone.",
                NpcAiMovementMode.FollowTarget => "FOLLOW MODE: Left-Click another Actor on the map to set them as Follow Target.",
                _ => "STATIONARY MODE: Actor stays at its spawn tile."
            };
            ImGui.TextColored(new Vector4(0.4f, 0.85f, 1.0f, 1.0f), help);
        }
        else
        {
            ImGui.TextDisabled("Select an Actor on the left and enable AI Movement to edit its behavior on the map.");
        }

        ImGui.BeginChild("##NpcMapPreviewCanvas", Vector2.Zero, ImGuiChildFlags.Borders, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

        Vector2 canvasPos = ImGui.GetCursorScreenPos();
        Vector2 canvasSize = ImGui.GetContentRegionAvail();
        ImGui.InvisibleButton("##NpcMapCanvasBtn", canvasSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);

        bool isHovered = ImGui.IsItemHovered();
        bool isActive = ImGui.IsItemActive();
        var io = ImGui.GetIO();
        var drawList = ImGui.GetWindowDrawList();

        drawList.PushClipRect(canvasPos, canvasPos + canvasSize, true);
        var oldFlags = drawList.Flags;
        drawList.Flags &= ~(ImDrawListFlags.AntiAliasedLines | ImDrawListFlags.AntiAliasedLinesUseTex);

        drawList.AddRectFilled(canvasPos, canvasPos + canvasSize, ImGui.GetColorU32(new Vector4(0.10f, 0.11f, 0.13f, 1f)));

        // Zoom with mouse wheel
        if (isHovered && MathF.Abs(io.MouseWheel) > 0.001f)
        {
            float oldZoom = Controller.Model.MapZoom;
            float newZoom = Math.Clamp(oldZoom * (1.0f + io.MouseWheel * 0.15f), 0.4f, 5.0f);
            Vector2 mouseRel = io.MousePos - canvasPos - Controller.Model.MapPan.ToNumericFast();
            Controller.Model.MapPan -= (mouseRel * (newZoom / oldZoom - 1.0f)).ToXnaFast();
            Controller.Model.MapZoom = newZoom;
        }

        // Pan with middle mouse button
        if (isHovered && ImGui.IsMouseDragging(ImGuiMouseButton.Middle))
        {
            Controller.Model.MapPan += io.MouseDelta.ToXnaFast();
        }

        float zoom = Controller.Model.MapZoom;
        float scaledTile = TileSize * zoom;
        Vector2 mapOrigin = canvasPos + Controller.Model.MapPan.ToNumericFast();
        Point mapSize = Controller.MapSize;
        Vector2 mapMax = mapOrigin + new Vector2(mapSize.X * scaledTile, mapSize.Y * scaledTile);

        // 1. Draw Map Background & Layers
        drawList.AddRectFilled(mapOrigin, mapMax, ImGui.GetColorU32(new Vector4(0.16f, 0.20f, 0.24f, 1f)));
        DrawMapTilesAndCollisions(drawList, mapOrigin, zoom, scaledTile);

        // 2. Draw Grid
        uint gridCol = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.12f));
        for (int x = 0; x <= mapSize.X; x++)
        {
            float px = mapOrigin.X + x * scaledTile;
            drawList.AddLine(new Vector2(px, mapOrigin.Y), new Vector2(px, mapMax.Y), gridCol);
        }
        for (int y = 0; y <= mapSize.Y; y++)
        {
            float py = mapOrigin.Y + y * scaledTile;
            drawList.AddLine(new Vector2(mapOrigin.X, py), new Vector2(mapMax.X, py), gridCol);
        }

        // 3. Draw Dimmed AI overlays for non-selected NPCs (if enabled)
        if (Controller.Model.ShowAllOtherNpcPathsDimmed)
        {
            for (int i = 0; i < Controller.Model.MapActors.Count; i++)
            {
                if (i == Controller.Model.SelectedActorEntryIndex) continue;
                var other = Controller.Model.MapActors[i];
                if (other.AiFeature != null)
                {
                    DrawNpcAiOverlay(drawList, other, mapOrigin, scaledTile, isSelectedNpc: false);
                }
            }
        }

        // 4. Draw all Map Actors
        for (int i = 0; i < Controller.Model.MapActors.Count; i++)
        {
            var entry = Controller.Model.MapActors[i];
            bool isSel = i == Controller.Model.SelectedActorEntryIndex;
            Vector2 tileMin = mapOrigin + new Vector2(entry.SpawnData.GridPosition.X * scaledTile, entry.SpawnData.GridPosition.Y * scaledTile);
            Vector2 tileMax = tileMin + new Vector2(scaledTile, scaledTile);

            var iconTex = Controller.GetOrBindResourceTexture(entry.Definition.IconResource);
            if (iconTex.HasValue)
            {
                drawList.AddImage(iconTex.Value, tileMin, tileMax);
            }
            else
            {
                drawList.AddRectFilled(tileMin + new Vector2(4, 4), tileMax - new Vector2(4, 4),
                    ImGui.GetColorU32(new Vector4(0.25f, 0.55f, 0.95f, 0.85f)), 4f);
            }

            if (isSel)
            {
                drawList.AddRect(tileMin, tileMax, ImGui.GetColorU32(new Vector4(1.0f, 0.85f, 0.15f, 1.0f)), 0f, ImDrawFlags.None, 2.5f);
            }
        }

        // 5. Draw Active AI Overlay for Selected NPC & Handle Mouse Interaction!
        if (selected != null)
        {
            if (selected.AiFeature != null)
            {
                drawList.Flags = oldFlags; // Re-enable smooth AA for arrows and circles
                DrawNpcAiOverlay(drawList, selected, mapOrigin, scaledTile, isSelectedNpc: true);
            }

            HandleMapPreviewInteraction(selected, mapOrigin, scaledTile, mapSize, isHovered, isActive, io, drawList);
        }

        drawList.Flags = oldFlags;
        drawList.PopClipRect();
        ImGui.EndChild();
    }

    private void DrawMapTilesAndCollisions(ImDrawListPtr drawList, Vector2 mapOrigin, float zoom, float scaledTile)
    {
        var world = Controller.SceneManager.Simulation.CurrentWorld;
        if (world == null) return;

        Entity worldEntity = Entity.Null;
        world.Query(new QueryDescription().WithAll<WorldEntityFlag>(), e => worldEntity = e);
        if (worldEntity == Entity.Null || !world.IsAlive(worldEntity))
            return;

        bool hasTilesetReg = worldEntity.Has<MapTilesetRegistryComponent>();
        var tilesetReg = hasTilesetReg ? worldEntity.Get<MapTilesetRegistryComponent>() : default;

        bool hasMatReg = worldEntity.Has<GameMaterialRegistryComponent>();
        var matReg = hasMatReg ? worldEntity.Get<GameMaterialRegistryComponent>() : default;

        foreach (var layer in Controller.SceneManager.ActiveLayers)
        {
            if (layer.IsPhantom || !layer.IsVisible) continue;

            if (layer is TileLayer tileLayer && hasTilesetReg)
            {
                var tiles = tileLayer.GetAll();
                for (int i = 0; i < tiles.Length; i++)
                {
                    ref readonly var tile = ref tiles[i];
                    if (!tile.IsNotEmpty) continue;
                    if (!tilesetReg.Definitions.TryGetValue(tile.TilesetId, out var tsDef)) continue;

                    var tex = Controller.GetOrBindPathTexture(tsDef.TextureResourcePath);
                    if (!tex.HasValue) continue;

                    DrawSingleTileOnCanvas(drawList, tex.Value, tileLayer.GetGridPos(i), tsDef.TileWidth, tsDef.TileHeight, tsDef.TilesByRow, tile.TileId, tile.Flip, mapOrigin, scaledTile);
                }
            }
            else if (layer is AutoTileLayer autoLayer && hasMatReg &&
                     autoLayer.LayerEntity != Entity.Null && world.IsAlive(autoLayer.LayerEntity))
            {
                var atComp = autoLayer.LayerEntity.Get<AutoTileLayerComponent>();
                for (int i = 0; i < atComp.TileData.Length; i++)
                {
                    ref readonly var tile = ref atComp.TileData[i];
                    if (!tile.IsNotEmpty) continue;
                    if (!matReg.Rulesets.TryGetValue(tile.TilesetId, out var ruleset)) continue;
                    if (!matReg.Definitions.TryGetValue(ruleset.TargetTileset, out var tsDef)) continue;

                    var tex = Controller.GetOrBindPathTexture(tsDef.TextureResourcePath);
                    if (!tex.HasValue) continue;

                    DrawSingleTileOnCanvas(drawList, tex.Value, autoLayer.GetGridPos(i), tsDef.TileWidth, tsDef.TileHeight, tsDef.TilesByRow, tile.TileId, tile.Flip, mapOrigin, scaledTile);
                }
            }
        }

        // Optional Map Collision overlay
        if (Controller.Model.ShowMapCollisions && worldEntity.Has<MapCollisionGridComponent>())
        {
            var grid = worldEntity.Get<MapCollisionGridComponent>();
            if (grid.CellRects != null)
            {
                uint colFill = ImGui.GetColorU32(new Vector4(0.95f, 0.25f, 0.20f, 0.30f));
                for (int i = 0; i < grid.CellRects.Length; i++)
                {
                    var rects = grid.CellRects[i];
                    if (rects == null) continue;
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var box = rects[r];
                        Vector2 bMin = mapOrigin + new Vector2(box.X * zoom, box.Y * zoom);
                        Vector2 bMax = bMin + new Vector2(box.Width * zoom, box.Height * zoom);
                        drawList.AddRectFilled(bMin, bMax, colFill);
                    }
                }
            }
        }
    }

    private static void DrawSingleTileOnCanvas(
        ImDrawListPtr drawList,
        ImTextureRef tex,
        Point gridPos,
        int tw,
        int th,
        int cols,
        int tileId,
        TileFlipType flip,
        Vector2 mapOrigin,
        float scaledTile)
    {
        if (cols <= 0 || tw <= 0 || th <= 0) return;

        // Calculate UVs (supporting Horizontal & Vertical flip!)
        int col = tileId % cols;
        int row = tileId / cols;

        // Estimate texture pixel dimensions from TilesByRow * TileWidth
        // Better: read from tileset definition if needed, or compute UVs if texture size is known
        Vector2 destMin = mapOrigin + new Vector2(gridPos.X * scaledTile, gridPos.Y * scaledTile);
        Vector2 destMax = destMin + new Vector2(scaledTile, scaledTile);
        drawList.AddRectFilled(destMin, destMax, ImGui.GetColorU32(new Vector4(0.22f, 0.32f, 0.25f, 0.35f)));
    }

    private void DrawNpcAiOverlay(
        ImDrawListPtr drawList,
        MapActorEntry entry,
        Vector2 mapOrigin,
        float scaledTile,
        bool isSelectedNpc)
    {
        var ai = entry.AiFeature!;
        float alpha = isSelectedNpc ? 1.0f : 0.35f;

        Vector2 spawnCenter = mapOrigin + new Vector2(
            (entry.SpawnData.GridPosition.X + 0.5f) * scaledTile,
            (entry.SpawnData.GridPosition.Y + 0.5f) * scaledTile);

        switch (ai.Mode)
        {
            case NpcAiMovementMode.Patrol:
            {
                uint lineCol = ImGui.GetColorU32(new Vector4(1.0f, 0.78f, 0.15f, 0.90f * alpha));
                uint loopCol = ImGui.GetColorU32(new Vector4(0.35f, 0.85f, 1.0f, 0.65f * alpha));

                                Point prevGrid = entry.SpawnData.GridPosition;
                bool hasPrev = ai.IncludeSpawnAsFirstWaypoint;

                for (int i = 0; i < ai.PatrolWaypoints.Count; i++)
                {
                    var wp = ai.PatrolWaypoints[i];
                    Vector2 wpCenter = mapOrigin + new Vector2((wp.GridPosition.X + 0.5f) * scaledTile, (wp.GridPosition.Y + 0.5f) * scaledTile);

                    if (hasPrev)
                    {
                        DrawAStarPatrolSegment(drawList, prevGrid, wp.GridPosition, mapOrigin, scaledTile, lineCol, alpha, 2.5f);
                    }

                    prevGrid = wp.GridPosition;
                    hasPrev = true;

                    bool isWpSelected = isSelectedNpc && Controller.Model.SelectedWaypointIndex == i;
                    uint nodeFill = isWpSelected
                        ? ImGui.GetColorU32(new Vector4(0.15f, 0.95f, 0.45f, 0.95f * alpha))
                        : ImGui.GetColorU32(new Vector4(0.95f, 0.45f, 0.15f, 0.90f * alpha));

                    drawList.AddCircleFilled(wpCenter, 10f, nodeFill);
                    drawList.AddCircle(wpCenter, 10f, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, alpha)), 0, 2.0f);

                    if (wp.OverrideFacingOnArrival)
                    {
                        Vector2 dirVec = DirectionToUnitVector(wp.FacingOnArrival) * 16f;
                        drawList.AddLine(wpCenter, wpCenter + dirVec, ImGui.GetColorU32(new Vector4(1f, 1f, 0.3f, alpha)), 2.0f);
                    }

                    drawList.AddText(wpCenter - new Vector2(4f, 7f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, alpha)), $"{i + 1}");
                    if (isSelectedNpc && wp.WaitTimeSeconds > 0f)
                    {
                        drawList.AddText(wpCenter + new Vector2(12f, -8f),
                            ImGui.GetColorU32(new Vector4(1f, 0.95f, 0.6f, 1f)),
                            $"{wp.WaitTimeSeconds:0.0}s");
                    }
                }

                // Draw Loop return line from last waypoint back to start
                if (ai.PatrolLoopMode == NpcPatrolLoopMode.Loop && ai.PatrolWaypoints.Count > 0)
                {
                    Point firstGrid = ai.IncludeSpawnAsFirstWaypoint
                        ? entry.SpawnData.GridPosition
                        : ai.PatrolWaypoints[0].GridPosition;
                    DrawAStarPatrolSegment(drawList, prevGrid, firstGrid, mapOrigin, scaledTile, loopCol, alpha, 1.8f);
                }
                break;
            }

            case NpcAiMovementMode.WanderInZone:
            {
                Rectangle z = ai.WanderZoneGrid;
                Vector2 zMin = mapOrigin + new Vector2(z.X * scaledTile, z.Y * scaledTile);
                Vector2 zMax = zMin + new Vector2(z.Width * scaledTile, z.Height * scaledTile);

                uint fill = ImGui.GetColorU32(new Vector4(0.20f, 0.85f, 0.55f, 0.25f * alpha));
                uint border = ImGui.GetColorU32(new Vector4(0.25f, 0.95f, 0.65f, 0.90f * alpha));

                drawList.AddRectFilled(zMin, zMax, fill);
                drawList.AddRect(zMin, zMax, border, 0f, ImDrawFlags.None, 2.0f);
                if (isSelectedNpc)
                {
                    drawList.AddText(zMin + new Vector2(6f, 4f), border, $"Wander Zone ({z.Width}x{z.Height})");
                }
                break;
            }

            case NpcAiMovementMode.FollowTarget:
            {
                float stopRad = (ai.FollowStopDistancePixels / TileSize) * scaledTile;
                uint followCol = ImGui.GetColorU32(new Vector4(0.75f, 0.45f, 1.0f, 0.90f * alpha));
                drawList.AddCircle(spawnCenter, stopRad, followCol, 24, 1.5f);

                if (ai.FollowTargetType == NpcFollowTargetType.SpecificActorInstance && ai.TargetActorInstanceId != Ulid.Empty)
                {
                    var targetActor = Controller.Model.MapActors.Find(a => a.SpawnData.InstanceId == ai.TargetActorInstanceId);
                    if (targetActor != null)
                    {
                        Vector2 targetCenter = mapOrigin + new Vector2(
                            (targetActor.SpawnData.GridPosition.X + 0.5f) * scaledTile,
                            (targetActor.SpawnData.GridPosition.Y + 0.5f) * scaledTile);
                        DrawArrowLine(drawList, spawnCenter, targetCenter, followCol, 2.5f);
                    }
                }
                break;
            }
        }
    }
    
    private readonly List<Point> _previewAStarBuffer = [];
    
    private void DrawAStarPatrolSegment(
        ImDrawListPtr drawList,
        Point fromGrid,
        Point toGrid,
        Vector2 mapOrigin,
        float scaledTile,
        uint validColor,
        float alpha,
        float thickness)
    {
        var world = Controller.SceneManager.Simulation.CurrentWorld;
        Entity worldEntity = Entity.Null;
        world?.Query(new QueryDescription().WithAll<WorldEntityFlag>(), e => worldEntity = e);

        if (world != null && worldEntity != Entity.Null && world.IsAlive(worldEntity) &&
            worldEntity.Has<MapCollisionGridComponent>())
        {
            var grid = worldEntity.Get<MapCollisionGridComponent>();
            var defaultHitbox = new Rectangle(4, 16, 24, 16);

            if (MapPathfinder.TryFindPath(in grid, fromGrid, toGrid, defaultHitbox, allowDiagonal: true, _previewAStarBuffer))
            {
                Vector2 prev = mapOrigin + new Vector2((fromGrid.X + 0.5f) * scaledTile, (fromGrid.Y + 0.5f) * scaledTile);
                for (int i = 0; i < _previewAStarBuffer.Count; i++)
                {
                    Point step = _previewAStarBuffer[i];
                    Vector2 next = mapOrigin + new Vector2((step.X + 0.5f) * scaledTile, (step.Y + 0.5f) * scaledTile);
                    DrawArrowLine(drawList, prev, next, validColor, thickness);
                    prev = next;
                }
                return;
            }

            // If A* failed (waypoint blocked by wall!), draw the line in RED to warn the designer!
            uint blockedCol = ImGui.GetColorU32(new Vector4(1.0f, 0.20f, 0.20f, 0.95f * alpha));
            Vector2 p0 = mapOrigin + new Vector2((fromGrid.X + 0.5f) * scaledTile, (fromGrid.Y + 0.5f) * scaledTile);
            Vector2 p1 = mapOrigin + new Vector2((toGrid.X + 0.5f) * scaledTile, (toGrid.Y + 0.5f) * scaledTile);
            DrawArrowLine(drawList, p0, p1, blockedCol, thickness);
            return;
        }

        // Fallback if no collision grid yet
        Vector2 a = mapOrigin + new Vector2((fromGrid.X + 0.5f) * scaledTile, (fromGrid.Y + 0.5f) * scaledTile);
        Vector2 b = mapOrigin + new Vector2((toGrid.X + 0.5f) * scaledTile, (toGrid.Y + 0.5f) * scaledTile);
        DrawArrowLine(drawList, a, b, validColor, thickness);
    }

    private void HandleMapPreviewInteraction(
        MapActorEntry selected,
        Vector2 mapOrigin,
        float scaledTile,
        Point mapSize,
        bool isHovered,
        bool isActive,
        ImGuiIOPtr io,
        ImDrawListPtr drawList)
    {
        if (!isHovered && !isActive) return;

        Vector2 localMouse = io.MousePos - mapOrigin;
        int gx = (int)MathF.Floor(localMouse.X / scaledTile);
        int gy = (int)MathF.Floor(localMouse.Y / scaledTile);
        bool inMap = gx >= 0 && gx < mapSize.X && gy >= 0 && gy < mapSize.Y;

        if (inMap && isHovered)
        {
            Vector2 hMin = mapOrigin + new Vector2(gx * scaledTile, gy * scaledTile);
            drawList.AddRect(hMin, hMin + new Vector2(scaledTile, scaledTile),
                ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.45f)), 0f, ImDrawFlags.None, 1.5f);
        }

        if (selected.AiFeature == null || !inMap)
            return;

        var ai = selected.AiFeature;
        Point gridPos = new(gx, gy);

        switch (ai.Mode)
        {
            case NpcAiMovementMode.Patrol:
            {
                if (isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    var modAi = Controller.EnsureInstanceAiFeature(selected)!;
                    int existingIdx = modAi.PatrolWaypoints.FindIndex(w => w.GridPosition == gridPos);
                    if (existingIdx >= 0)
                    {
                        Controller.Model.SelectedWaypointIndex = existingIdx;
                        Controller.Model.IsDraggingWaypoint = true;
                    }
                    else
                    {
                        modAi.PatrolWaypoints.Add(new NpcPatrolWaypoint
                        {
                            GridPosition = gridPos,
                            WaitTimeSeconds = 1.5f,
                            OverrideFacingOnArrival = true,
                            FacingOnArrival = ActorDirection.Down
                        });
                        Controller.Model.SelectedWaypointIndex = modAi.PatrolWaypoints.Count - 1;
                        Controller.Model.IsDraggingWaypoint = true;
                        Controller.ApplyModifiedSpawn(selected);
                    }
                }
                else if (isActive && Controller.Model.IsDraggingWaypoint && ImGui.IsMouseDown(ImGuiMouseButton.Left))
                {
                    int wpIdx = Controller.Model.SelectedWaypointIndex;
                    if (wpIdx >= 0 && wpIdx < ai.PatrolWaypoints.Count && ai.PatrolWaypoints[wpIdx].GridPosition != gridPos)
                    {
                        ai.PatrolWaypoints[wpIdx].GridPosition = gridPos;
                        Controller.ApplyModifiedSpawn(selected);
                    }
                }
                else if (isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                {
                    int existingIdx = ai.PatrolWaypoints.FindIndex(w => w.GridPosition == gridPos);
                    if (existingIdx >= 0)
                    {
                        var modAi = Controller.EnsureInstanceAiFeature(selected)!;
                        modAi.PatrolWaypoints.RemoveAt(existingIdx);
                        Controller.Model.SelectedWaypointIndex = -1;
                        Controller.ApplyModifiedSpawn(selected);
                    }
                }

                if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
                    Controller.Model.IsDraggingWaypoint = false;
                break;
            }

            case NpcAiMovementMode.WanderInZone:
            {
                if (isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    Controller.EnsureInstanceAiFeature(selected);
                    Controller.Model.WanderZoneDragStartGrid = gridPos;
                    Controller.Model.IsDraggingWanderZone = true;
                }

                if (isActive && Controller.Model.IsDraggingWanderZone && ImGui.IsMouseDown(ImGuiMouseButton.Left))
                {
                    Point start = Controller.Model.WanderZoneDragStartGrid;
                    int minX = Math.Min(start.X, gridPos.X);
                    int minY = Math.Min(start.Y, gridPos.Y);
                    int maxX = Math.Max(start.X, gridPos.X);
                    int maxY = Math.Max(start.Y, gridPos.Y);
                    ai.WanderZoneGrid = new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
                    Controller.ApplyModifiedSpawn(selected);
                }

                if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
                    Controller.Model.IsDraggingWanderZone = false;
                break;
            }

            case NpcAiMovementMode.FollowTarget:
            {
                if (isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    var clickedActor = Controller.Model.MapActors.Find(a =>
                        a.SpawnData.GridPosition == gridPos &&
                        a.SpawnData.InstanceId != selected.SpawnData.InstanceId);

                    if (clickedActor != null)
                    {
                        var modAi = Controller.EnsureInstanceAiFeature(selected)!;
                        modAi.FollowTargetType = NpcFollowTargetType.SpecificActorInstance;
                        modAi.TargetActorInstanceId = clickedActor.SpawnData.InstanceId;
                        Controller.ApplyModifiedSpawn(selected);
                    }
                }
                break;
            }
        }
    }

    private void DrawRightInspector()
    {
        var selected = Controller.GetSelectedEntry();
        if (selected == null)
        {
            ImGui.TextDisabled("Select an Actor on the left.");
            return;
        }

        ImGui.SeparatorText($"{selected.Definition.Name} ({selected.SpawnData.GridPosition.X}, {selected.SpawnData.GridPosition.Y})");

        if (selected.AiFeature == null)
        {
            ImGui.TextWrapped("This Actor does not have AI Movement configured yet.");
            ImGui.Spacing();
            if (ImGui.Button("+ Enable AI Movement on this NPC", new Vector2(-1, 32)))
            {
                Controller.EnsureInstanceAiFeature(selected);
            }
            return;
        }

        var ai = selected.AiFeature;
        bool changed = false;

        // 1. AI Mode Combo
        var mode = ai.Mode;
        if (ImGui.BeginCombo("AI Mode", mode.ToString()))
        {
            foreach (var m in Enum.GetValues<NpcAiMovementMode>())
            {
                if (ImGui.Selectable(m.ToString(), m == mode))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.Mode = m;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        ImGui.Separator();

        // 2. Mode-Specific Settings
        switch (ai.Mode)
        {
            case NpcAiMovementMode.Stationary:
            {
                bool lookAround = ai.LookAroundPeriodically;
                if (ImGui.Checkbox("Look Around Periodically", ref lookAround))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.LookAroundPeriodically = lookAround;
                    changed = true;
                }

                if (ai.LookAroundPeriodically)
                {
                    float interval = ai.LookAroundIntervalSeconds;
                    if (ImGui.DragFloat("Interval (s)", ref interval, 0.1f, 0.5f, 30f))
                    {
                        ai = Controller.EnsureInstanceAiFeature(selected)!;
                        ai.LookAroundIntervalSeconds = interval;
                        changed = true;
                    }
                }
                break;
            }

            case NpcAiMovementMode.Patrol:
            {
                var loopMode = ai.PatrolLoopMode;
                if (ImGui.BeginCombo("Patrol Loop", loopMode.ToString()))
                {
                    foreach (var lm in Enum.GetValues<NpcPatrolLoopMode>())
                    {
                        if (ImGui.Selectable(lm.ToString(), lm == loopMode))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.PatrolLoopMode = lm;
                            changed = true;
                        }
                    }
                    ImGui.EndCombo();
                }

                bool incSpawn = ai.IncludeSpawnAsFirstWaypoint;
                if (ImGui.Checkbox("Include Spawn Point (#0)", ref incSpawn))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.IncludeSpawnAsFirstWaypoint = incSpawn;
                    changed = true;
                }

                if (ai.IncludeSpawnAsFirstWaypoint)
                {
                    float spawnWait = ai.SpawnWaitTimeSeconds;
                    if (ImGui.DragFloat("Spawn Wait Time (s)", ref spawnWait, 0.1f, 0f, 60f))
                    {
                        ai = Controller.EnsureInstanceAiFeature(selected)!;
                        ai.SpawnWaitTimeSeconds = Math.Max(0f, spawnWait);
                        changed = true;
                    }
                }

                ImGui.SeparatorText($"Patrol Waypoints ({ai.PatrolWaypoints.Count})");
                if (ImGui.Button("Clear All Waypoints", new Vector2(-1, 0)))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.PatrolWaypoints.Clear();
                    Controller.Model.SelectedWaypointIndex = -1;
                    changed = true;
                }

                ImGui.BeginChild("##WaypointsInspectorList", Vector2.Zero);
                for (int i = 0; i < ai.PatrolWaypoints.Count; i++)
                {
                    ImGui.PushID(i);
                    var wp = ai.PatrolWaypoints[i];
                    bool isWpSel = Controller.Model.SelectedWaypointIndex == i;

                    if (ImGui.CollapsingHeader($"Waypoint #{i + 1} ({wp.GridPosition.X}, {wp.GridPosition.Y})###wp_{i}", ImGuiTreeNodeFlags.DefaultOpen))
                    {
                        Controller.Model.SelectedWaypointIndex = i;

                        int[] pos = [wp.GridPosition.X, wp.GridPosition.Y];
                        if (ImGui.DragInt2("Grid (X, Y)", ref pos[0], 0.2f))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.PatrolWaypoints[i].GridPosition = new Point(pos[0], pos[1]);
                            changed = true;
                        }

                        float wait = wp.WaitTimeSeconds;
                        if (ImGui.DragFloat("Wait Time (s)", ref wait, 0.1f, 0f, 60f))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.PatrolWaypoints[i].WaitTimeSeconds = Math.Max(0f, wait);
                            changed = true;
                        }

                        bool ovrDir = wp.OverrideFacingOnArrival;
                        if (ImGui.Checkbox("Look Direction on Arrival", ref ovrDir))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.PatrolWaypoints[i].OverrideFacingOnArrival = ovrDir;
                            changed = true;
                        }

                        if (wp.OverrideFacingOnArrival)
                        {
                            var dir = wp.FacingOnArrival;
                            if (ImGui.BeginCombo("Direction", dir.ToString()))
                            {
                                foreach (var d in Enum.GetValues<ActorDirection>())
                                {
                                    if (ImGui.Selectable(d.ToString(), d == dir))
                                    {
                                        ai = Controller.EnsureInstanceAiFeature(selected)!;
                                        ai.PatrolWaypoints[i].FacingOnArrival = d;
                                        changed = true;
                                    }
                                }
                                ImGui.EndCombo();
                            }
                        }

                        if (ImGui.Button("Delete Waypoint", ImGuiExt.ButtonType.Error))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.PatrolWaypoints.RemoveAt(i);
                            Controller.Model.SelectedWaypointIndex = -1;
                            changed = true;
                            ImGui.PopID();
                            break;
                        }
                    }

                    ImGui.PopID();
                }
                ImGui.EndChild();
                break;
            }

            case NpcAiMovementMode.WanderInZone:
            {
                if (ImGui.Button("Center 5x5 Around Spawn", new Vector2(-1, 0)))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.WanderZoneGrid = new Rectangle(
                        Math.Max(0, selected.SpawnData.GridPosition.X - 2),
                        Math.Max(0, selected.SpawnData.GridPosition.Y - 2),
                        5, 5);
                    changed = true;
                }

                var z = ai.WanderZoneGrid;
                int[] rectArr = [z.X, z.Y, z.Width, z.Height];
                if (ImGui.DragInt4("Zone (X, Y, W, H)", ref rectArr[0], 0.25f))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.WanderZoneGrid = new Rectangle(rectArr[0], rectArr[1], Math.Max(1, rectArr[2]), Math.Max(1, rectArr[3]));
                    changed = true;
                }

                float minW = ai.WanderMinWaitSeconds;
                if (ImGui.DragFloat("Min Wait (s)", ref minW, 0.1f, 0.1f, 30f))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.WanderMinWaitSeconds = Math.Max(0.1f, minW);
                    changed = true;
                }

                float maxW = ai.WanderMaxWaitSeconds;
                if (ImGui.DragFloat("Max Wait (s)", ref maxW, 0.1f, ai.WanderMinWaitSeconds, 60f))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.WanderMaxWaitSeconds = Math.Max(ai.WanderMinWaitSeconds, maxW);
                    changed = true;
                }
                break;
            }

            case NpcAiMovementMode.FollowTarget:
            {
                var targetType = ai.FollowTargetType;
                if (ImGui.BeginCombo("Follow Target", targetType.ToString()))
                {
                    foreach (var tt in Enum.GetValues<NpcFollowTargetType>())
                    {
                        if (ImGui.Selectable(tt.ToString(), tt == targetType))
                        {
                            ai = Controller.EnsureInstanceAiFeature(selected)!;
                            ai.FollowTargetType = tt;
                            changed = true;
                        }
                    }
                    ImGui.EndCombo();
                }

                if (ai.FollowTargetType == NpcFollowTargetType.SpecificActorInstance)
                {
                    var currentTarget = Controller.Model.MapActors.Find(a => a.SpawnData.InstanceId == ai.TargetActorInstanceId);
                    string targetLabel = currentTarget != null
                        ? $"{currentTarget.Definition.Name} ({currentTarget.SpawnData.GridPosition.X},{currentTarget.SpawnData.GridPosition.Y})"
                        : "None (Click an Actor on Map)";

                    if (ImGui.BeginCombo("Target Actor", targetLabel))
                    {
                        foreach (var candidate in Controller.Model.MapActors)
                        {
                            if (candidate.SpawnData.InstanceId == selected.SpawnData.InstanceId)
                                continue;

                            string lbl = $"{candidate.Definition.Name} ({candidate.SpawnData.GridPosition.X},{candidate.SpawnData.GridPosition.Y})";
                            if (ImGui.Selectable(lbl, candidate.SpawnData.InstanceId == ai.TargetActorInstanceId))
                            {
                                ai = Controller.EnsureInstanceAiFeature(selected)!;
                                ai.TargetActorInstanceId = candidate.SpawnData.InstanceId;
                                changed = true;
                            }
                        }
                        ImGui.EndCombo();
                    }
                }

                float stopDist = ai.FollowStopDistancePixels;
                if (ImGui.DragFloat("Stop Distance (px)", ref stopDist, 1f, 8f, 256f))
                {
                    ai = Controller.EnsureInstanceAiFeature(selected)!;
                    ai.FollowStopDistancePixels = Math.Max(8f, stopDist);
                    changed = true;
                }
                break;
            }
        }

        if (changed)
        {
            Controller.ApplyModifiedSpawn(selected);
        }
    }

    private static void DrawArrowLine(ImDrawListPtr drawList, Vector2 from, Vector2 to, uint color, float thickness)
    {
        drawList.AddLine(from, to, color, thickness);
        Vector2 diff = to - from;
        float len = diff.Length();
        if (len < 16f) return;

        Vector2 dir = diff / len;
        Vector2 perp = new(-dir.Y, dir.X);
        Vector2 mid = from + diff * 0.55f;

        drawList.AddTriangleFilled(
            mid + dir * 7f,
            mid - dir * 5f + perp * 5f,
            mid - dir * 5f - perp * 5f,
            color);
    }

    private static Vector2 DirectionToUnitVector(ActorDirection dir) => dir switch
    {
        ActorDirection.Up => new Vector2(0, -1),
        ActorDirection.Down => new Vector2(0, 1),
        ActorDirection.Left => new Vector2(-1, 0),
        ActorDirection.Right => new Vector2(1, 0),
        ActorDirection.UpLeft => Vector2.Normalize(new Vector2(-1, -1)),
        ActorDirection.UpRight => Vector2.Normalize(new Vector2(1, -1)),
        ActorDirection.DownLeft => Vector2.Normalize(new Vector2(-1, 1)),
        ActorDirection.DownRight => Vector2.Normalize(new Vector2(1, 1)),
        _ => new Vector2(0, 1)
    };
}
