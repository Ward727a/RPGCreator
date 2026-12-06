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
using System.Linq;
using System.Numerics;
using System.Reflection;
using Arch.Core;
using Hexa.NET.ImGui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework.Input;
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.ECS.Components;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.RuntimeLib.Scenes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Services.Map;
using GameTime = Microsoft.Xna.Framework.GameTime;

namespace RPGCreator.Player;

public partial class GamePlayer
{
    private bool _showDebugOverlay = true;
    private bool _wasF12Pressed;
    private Entity _selectedDebugEntity = Entity.Null;
    
    private bool _showWorldCollisions = false;
    private bool _showActorCollisions = false;
    private bool _showAiPatrols = false;
    private bool _showAiWanderZones = false;
    private bool _showAiLivePaths = true;

    
    private ImGuiRenderer? _debugImGuiRenderer;
    private SDL3.SDL.SDL_EventFilter? _sdlEventFilter;

    partial void InitializeDebugTools()
    {
        _debugImGuiRenderer = new ImGuiRenderer(this);
        var io = ImGui.GetIO();
        io.DisplaySize = new Vector2(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);

        unsafe
        {
            _sdlEventFilter = DebugImGui_SDLEventFilter;
            SDL3.SDL.SDL_AddEventWatch(_sdlEventFilter, IntPtr.Zero);
        }
    }
    
    private unsafe bool DebugImGui_SDLEventFilter(nint userdata, SDL3.SDL.SDL_Event* e)
    {
        var io = ImGui.GetIO();
        switch (e->type)
        {
            case (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_MOUSE_MOTION:
                io.AddMousePosEvent(e->motion.x, e->motion.y);
                break;
            case (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN:
            case (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP:
                int btn = e->button.button == 1 ? 0 : e->button.button == 3 ? 1 : 2;
                io.AddMouseButtonEvent(btn, e->type == (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN);
                break;
            case (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
                io.AddMouseWheelEvent(e->wheel.x, e->wheel.y);
                break;
            case (uint)SDL3.SDL.SDL_EventType.SDL_EVENT_WINDOW_RESIZED:
                io.DisplaySize = new Vector2(e->window.data1, e->window.data2);
                break;
        }
        return true;
    }

    partial void UpdateDebugTools(GameTime gameTime)
    {
        if (!Window.Title.Contains("[DEBUG"))
            Window.Title += " [DEBUG - F12: ECS Inspector]";

        var kb = Keyboard.GetState();
        bool f12Down = kb.IsKeyDown(Keys.F12);
        if (f12Down && !_wasF12Pressed)
        {
            _showDebugOverlay = !_showDebugOverlay;
        }
        _wasF12Pressed = f12Down;
        
        if (_showDebugOverlay && _debugImGuiRenderer != null)
        {
            var io = ImGui.GetIO();
            _debugCapturesMouse = io.WantCaptureMouse;
            _debugCapturesKeyboard = io.WantCaptureKeyboard;
        }
        else
        {
            _debugCapturesMouse = false;
            _debugCapturesKeyboard = false;
        }
    }

    partial void DrawDebugTools(GameTime gameTime)
    {
        if (!_showDebugOverlay || _debugImGuiRenderer == null)
            return;

        _debugImGuiRenderer.BeforeLayout(gameTime);
        if (_showAiPatrols || _showAiWanderZones)
        {
            DrawWorldAiDebugOverlay();
        }

        if (_showWorldCollisions)
        {
            DrawWorldCollisionDebugOverlay();
        }

        if (_showActorCollisions)
        {
            DrawActorCollisionDebugOverlay();
        }
        
        ImGui.SetNextWindowSize(new Vector2(460, 520), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Debug Tools (F12)", ref _showDebugOverlay))
        {
            double fps = gameTime.ElapsedGameTime.TotalSeconds > 0
                ? 1.0 / gameTime.ElapsedGameTime.TotalSeconds
                : 0;

            ImGui.Text($"FPS: {fps:F1} ({gameTime.ElapsedGameTime.TotalMilliseconds:F2} ms)");
            
            if (ImGui.BeginTabBar("DebugToolsTabBar", ImGuiTabBarFlags.Reorderable))
            {
                if (ImGui.BeginTabItem("ECS World Inspector"))
                {
                    DrawEcsInspectorWindow(gameTime);
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("Debug View"))
                {
                    DrawDebugViewWindow(gameTime);
                    ImGui.EndTabItem();
                }

                if (ImGui.BeginTabItem("Widget List"))
                {
                    DrawDebugWidgetList(gameTime);
                    ImGui.EndTabItem();
                }
                
                ImGui.EndTabBar();
            }
        }
        ImGui.End();
        _debugImGuiRenderer.AfterLayout();
    }

    private void DrawEcsInspectorWindow(GameTime gameTime)
    {

        var world = _sceneManager.Simulation.CurrentWorld;
        if (world == null)
        {
            ImGui.TextDisabled("No active ECS World loaded.");
            return;
        }

        ImGui.Text($"Entities: {world.Size} | Archetypes: {world.Archetypes.Count}");
        ImGui.Separator();

        if (ImGui.BeginTable("##EcsDebugSplit", 2, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable))
        {
            ImGui.TableSetupColumn("Entities", ImGuiTableColumnFlags.WidthFixed, 150f);
            ImGui.TableSetupColumn("Components", ImGuiTableColumnFlags.WidthStretch);

            // --- Left Column: Entity List ---
            ImGui.TableNextColumn();
            ImGui.BeginChild("##EntityListChild");
            var allQuery = new QueryDescription();
            world.Query(in allQuery, (Entity entity) =>
            {
                bool isSelected = _selectedDebugEntity == entity;
                if (ImGui.Selectable($"Entity #{entity.Id} (v{entity.Version})", isSelected))
                {
                    _selectedDebugEntity = entity;
                }
            });
            ImGui.EndChild();

            // --- Right Column: Component Inspector for Selected Entity ---
            ImGui.TableNextColumn();
            ImGui.BeginChild("##ComponentInspectorChild");
            if (_selectedDebugEntity != Entity.Null && world.IsAlive(_selectedDebugEntity))
            {
                var components = world.GetAllComponents(_selectedDebugEntity);
                ImGui.Text($"Entity #{_selectedDebugEntity.Id} ({components.Length} components)");
                ImGui.Separator();

                foreach (var comp in components)
                {
                    if (comp == null) continue;
                    var compType = comp.GetType();

                    if (ImGui.CollapsingHeader(compType.Name, ImGuiTreeNodeFlags.DefaultOpen))
                    {
                        ImGui.Indent();
                        DrawComponentFieldsAndProperties(comp, compType);
                        ImGui.Unindent();
                    }
                }
            }
            else
            {
                ImGui.TextDisabled("Select an entity on the left to inspect its components.");
            }
            ImGui.EndChild();

            ImGui.EndTable();
        }
    }

    private void DrawDebugViewWindow(GameTime gameTime)
    {
        ImGui.TextWrapped("Info: Those settings are per world.\nMeaning that you will need to press the 'Refresh' button each time you change the world.");

        if (ImGui.Button("Refresh"))
        {
            SyncDebugSettingsToWorld();
        }
        
        ImGui.SeparatorText("World Overlays");

        if (ImGui.Checkbox("Show Collisions (Map)", ref _showWorldCollisions))
            SyncDebugSettingsToWorld();
        
        if (ImGui.Checkbox("Show Collisions (Actors)", ref _showActorCollisions))
            SyncDebugSettingsToWorld();
        
        if (ImGui.Checkbox("Show AI Patrol Routes & Follow", ref _showAiPatrols))
            SyncDebugSettingsToWorld();

        if (ImGui.Checkbox("Show AI Wander Zones", ref _showAiWanderZones))
            SyncDebugSettingsToWorld();

        if (_showAiPatrols || _showAiWanderZones)
        {
            ImGui.Indent();
            ImGui.Checkbox("Show Live A* Path Steps & State Text", ref _showAiLivePaths);
            ImGui.Unindent();
        }
    }

    private void DrawDebugWidgetList(GameTime gameTime)
    {
        var uiManager = _provider.GetService<IUiManager>();

        if (uiManager == null)
        {
            ImGui.TextWrapped("ERROR! No UiManager detected!");
            return;
        };
        
        var openedWidgets = uiManager.GetOpenWidgets().ToList();

        if (ImGui.BeginTable("##OpenedWidgets", 6,
                ImGuiTableFlags.Resizable | ImGuiTableFlags.Reorderable | ImGuiTableFlags.Sortable))
        {
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.DefaultSort);
            ImGui.TableSetupColumn("Owner");
            ImGui.TableSetupColumn("Target");
            ImGui.TableSetupColumn("InstanceId");
            ImGui.TableSetupColumn("DefinitionId");
            ImGui.TableSetupColumn("RootControls");
            
            ImGui.TableHeadersRow();

            ImGuiTableSortSpecsPtr sortSpecs = ImGui.TableGetSortSpecs();

            if (sortSpecs is { IsNull: false, SpecsCount: > 0 })
            {
                unsafe
                {
                    ImGuiTableColumnSortSpecs spec = sortSpecs.Specs[0];
                    bool ascending = spec.SortDirection == ImGuiSortDirection.Ascending;
                    
                    openedWidgets.Sort((a, b) =>
                    {
                        int cmp = spec.ColumnIndex switch
                        {
                            0 => string.Compare(a.Definition.Name, b.Definition.Name, StringComparison.Ordinal),
                            1 => (a.OwnerEntity != default ? a.OwnerEntity.Id : -1).CompareTo(b.OwnerEntity != default
                                ? b.OwnerEntity.Id
                                : -1),
                            2 => (a.TargetEntity != default ? a.TargetEntity.Id : -1).CompareTo(
                                b.TargetEntity != default ? b.TargetEntity.Id : -1),
                            3 => a.InstanceId.CompareTo(b.InstanceId),
                            4 => a.Definition.AssetId.CompareTo(b.Definition.AssetId),
                            5 => a.RootControls.Count.CompareTo(b.RootControls.Count),
                            _ => 0,
                        };
                        
                        return ascending ? cmp : -cmp;
                    });
                }

                sortSpecs.SpecsDirty = false;
            }
            
            var clipper = ImGui.ImGuiListClipper();

            clipper.Begin(openedWidgets.Count);

            while (clipper.Step())
            {
                for (int i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
                {
                    var widget = openedWidgets[i];

                    ImGui.TableNextRow();

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.Definition.Name);
                    SetupCopyMenu(widget.Definition.Name, i+1, 0);

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.OwnerEntity != default ? widget.OwnerEntity.Id.ToString() : "-1");
                    SetupCopyMenu(widget.OwnerEntity != default ? widget.OwnerEntity.Id.ToString() : "-1", i+1, 1);

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.TargetEntity != default ? widget.TargetEntity.Id.ToString() : "-1");
                    SetupCopyMenu(widget.TargetEntity != default ? widget.TargetEntity.Id.ToString() : "-1", i+1, 2);

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.InstanceId.ToString());
                    SetupCopyMenu(widget.InstanceId.ToString(), i+1, 3);

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.Definition.AssetId.ToString());
                    SetupCopyMenu(widget.Definition.AssetId.ToString(), i+1, 4);

                    ImGui.TableNextColumn();
                    ImGui.Text(widget.RootControls.Count.ToString());
                    SetupCopyMenu(widget.RootControls.Count.ToString(), i+1, 5);
                }
            }
                
            ImGui.EndTable();
        }

        void SetupCopyMenu(string copyContent, int row, int col)
        {
            if (ImGui.BeginPopupContextItem("menu"+row+col))
            {
                if(ImGui.Button("Copy content##" + row + col))
                {
                    ImGui.SetClipboardText(copyContent);
                    ImGui.CloseCurrentPopup();
                }
                ImGui.EndPopup();
            }
        }
    }

    private void SyncDebugSettingsToWorld()
    {
        if (_sceneManager?.Simulation.CurrentWorld == null)
            return;

        _sceneManager.Simulation.AttachWorldComponent(new DebugSettingComponent
        {
            ShowWorldCollisions = _showWorldCollisions,
            ShowActorCollisions = _showActorCollisions,
            ShowAiPatrolPoint = _showAiPatrols,
            ShowAiWanderZone = _showAiWanderZones
        });
    }

    private void DrawActorCollisionDebugOverlay()
    {
        var world = _sceneManager.Simulation.CurrentWorld;
        if (world == null)
            return;
        
        var camMatrix = Microsoft.Xna.Framework.Matrix.Identity;
        var camQuery = new QueryDescription().WithAll<CameraComponent>();
        world.Query(in camQuery, (ref CameraComponent cam) =>
        {
            if (cam.IsActive)
                camMatrix = cam.ViewMatrix;
        });

        var drawList = ImGui.GetBackgroundDrawList();
        const int tileSize = 32;

        Vector2 WorldToScreen(Vector2 worldPos)
        {
            var xnaVec = Microsoft.Xna.Framework.Vector2.Transform(
                new Microsoft.Xna.Framework.Vector2(worldPos.X, worldPos.Y),
                camMatrix);
            return new Vector2(xnaVec.X, xnaVec.Y);
        }

        var actorCollisionQuery = new QueryDescription().WithAll<ActorColliderComponent, TransformComponent>();
        world.Query(in actorCollisionQuery,
            (ref ActorColliderComponent actorCollider, ref TransformComponent transform) =>
            {
                var isSolid = actorCollider.IsSolid;
                
                var colorOut = isSolid ? new Vector4(0.85f, 0.72f, 0.17f, 1f) : new Vector4(0.15f, 0.69f, 0.56f, 1f);
                var border = ImGui.GetColorU32(colorOut);
                var fill =  ImGui.GetColorU32(colorOut with { W = 0.5f });
                
                Vector2 actorCenterWorld = transform.Position;
                Vector2 actorCenterScreen = WorldToScreen(actorCenterWorld);

                var colliderRectangle = actorCollider.LocalBounds;
                Vector2 zMin = WorldToScreen(new Vector2(actorCenterWorld.X + colliderRectangle.X, actorCenterWorld.Y + colliderRectangle.Y));
                Vector2 zMax = WorldToScreen(new Vector2((actorCenterWorld.X + colliderRectangle.X + colliderRectangle.Width), (actorCenterWorld.Y + colliderRectangle.Y + colliderRectangle.Height)));
                
                drawList.AddRectFilled(zMin, zMax, fill);
                drawList.AddRect(zMin, zMax, border, 0f, ImDrawFlags.None, 2.0f);
            });
    }


    private bool _definedColor = false;
    private uint _autoFillColor;
    private uint _solidFillColor;
    private uint _passableFillColor;
    private uint _autoBorderColor;
    private uint _solidBorderColor;
    private uint _passableBorderColor;

    private void DrawWorldCollisionDebugOverlay()
    {

        if (!_definedColor)
        {
            _autoFillColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.53f, 0.34f, 0.15f, .22f));
            _solidFillColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.53f, 0.18f, 0.18f, .22f));
            _passableFillColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.18f, 0.51f, 0.24f, .22f));
            _autoBorderColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.53f, 0.34f, 0.15f, .80f));
            _solidBorderColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.53f, 0.18f, 0.18f, .80f));
            _passableBorderColor = ImGui.ColorConvertFloat4ToU32(new Vector4(0.18f, 0.51f, 0.24f, .80f));
            _definedColor = true;
        }
        
        var world = _sceneManager.Simulation.CurrentWorld;
        if (world == null)
            return;
        
        var camMatrix = Microsoft.Xna.Framework.Matrix.Identity;
        var camQuery = new QueryDescription().WithAll<CameraComponent>();
        world.Query(in camQuery, (ref CameraComponent cam) =>
        {
            if (cam.IsActive)
                camMatrix = cam.ViewMatrix;
        });

        var drawList = ImGui.GetBackgroundDrawList();
        const int tileSize = 32;

        Vector2 WorldToScreen(Vector2 worldPos)
        {
            var xnaVec = Microsoft.Xna.Framework.Vector2.Transform(
                new Microsoft.Xna.Framework.Vector2(worldPos.X, worldPos.Y),
                camMatrix);
            return new Vector2(xnaVec.X, xnaVec.Y);
        }

        var actorCollisionQuery = new QueryDescription().WithAll<MapCollisionGridComponent, WorldEntityFlag>();
        world.Query(in actorCollisionQuery,
            (ref MapCollisionGridComponent grid) =>
            {
                int total = grid.Width * grid.Height;


                for (int i = 0; i < total; i++)
                {
                    var mode = grid.CellOverrides[i];
                    if (mode == CollisionOverrideType.ForcePassable)
                    {
                        int cx = i % grid.Width;
                        int cy = i / grid.Width;

                        Vector2 zMin = WorldToScreen(new Vector2(cx * grid.CellSize, cy * grid.CellSize));
                        Vector2 zMax = WorldToScreen(new Vector2((cx * grid.CellSize) + grid.CellSize, (cy * grid.CellSize) + grid.CellSize));
                        
                        drawList.AddRectFilled(zMin, zMax, _passableFillColor);
                        drawList.AddRect(zMin, zMax, _passableBorderColor, 0f, ImDrawFlags.None, 1.0f);
                        continue;
                    }
                    
                    var rects = grid.CellRects[i];
                    if (rects == null) continue;
                    uint drawColFill = mode == CollisionOverrideType.ForceSolid ? _solidFillColor : _autoFillColor;
                    uint drawColBorder = mode == CollisionOverrideType.ForceSolid ? _solidBorderColor : _autoBorderColor;
                    for (int r = 0; r < rects.Count; r++)
                    {
                        var box = rects[r];
                        Vector2 zMin = WorldToScreen(new Vector2(box.X, box.Y));
                        Vector2 zMax = WorldToScreen(new Vector2(box.X + box.Width, box.Y + box.Height));
                        
                        drawList.AddRectFilled(zMin, zMax, drawColFill);
                        drawList.AddRect(zMin, zMax, drawColBorder, 0f, ImDrawFlags.None, 1.0f);
                    }
                }
            });
    }
    
    private void DrawWorldAiDebugOverlay()
    {
        var world = _sceneManager.Simulation.CurrentWorld;
        if (world == null)
            return;

        var camMatrix = Microsoft.Xna.Framework.Matrix.Identity;
        var camQuery = new QueryDescription().WithAll<CameraComponent>();
        world.Query(in camQuery, (ref CameraComponent cam) =>
        {
            if (cam.IsActive)
                camMatrix = cam.ViewMatrix;
        });

        var drawList = ImGui.GetBackgroundDrawList();
        const int tileSize = 32;

        Vector2 WorldToScreen(Vector2 worldPos)
        {
            var xnaVec = Microsoft.Xna.Framework.Vector2.Transform(
                new Microsoft.Xna.Framework.Vector2(worldPos.X, worldPos.Y),
                camMatrix);
            return new Vector2(xnaVec.X, xnaVec.Y);
        }

        var aiQuery = new QueryDescription().WithAll<ActorAiMovementComponent, TransformComponent>();
        world.Query(in aiQuery, (ref ActorAiMovementComponent ai, ref TransformComponent transform) =>
        {
            if (ai.Config == null)
                return;

            var cfg = ai.Config;
            Vector2 npcCenterWorld = transform.Position + new Vector2(tileSize * 0.5f, tileSize * 0.5f);
            Vector2 npcCenterScreen = WorldToScreen(npcCenterWorld);

            if (_showAiWanderZones && cfg.Mode == NpcAiMovementMode.WanderInZone)
            {
                var z = cfg.WanderZoneGrid;
                Vector2 zMin = WorldToScreen(new Vector2(z.X * tileSize, z.Y * tileSize));
                Vector2 zMax = WorldToScreen(new Vector2((z.X + z.Width) * tileSize, (z.Y + z.Height) * tileSize));

                uint fill = ImGui.GetColorU32(new Vector4(0.20f, 0.90f, 0.55f, 0.22f));
                uint border = ImGui.GetColorU32(new Vector4(0.25f, 1.0f, 0.65f, 0.90f));
                drawList.AddRectFilled(zMin, zMax, fill);
                drawList.AddRect(zMin, zMax, border, 0f, ImDrawFlags.None, 2.0f);

                if (ai.HasWanderDestination)
                {
                    Vector2 destScreen = WorldToScreen(new Vector2(
                        (ai.WanderTargetGrid.X + 0.5f) * tileSize,
                        (ai.WanderTargetGrid.Y + 0.5f) * tileSize));
                    drawList.AddCircleFilled(destScreen, 5f, border);
                    drawList.AddLine(npcCenterScreen, destScreen, border, 1.5f);
                }
            }

            if (_showAiPatrols && cfg.Mode == NpcAiMovementMode.Patrol)
            {
                uint routeCol = ImGui.GetColorU32(new Vector4(1.0f, 0.80f, 0.15f, 0.85f));
                uint activeWpCol = ImGui.GetColorU32(new Vector4(0.20f, 1.0f, 0.40f, 1.0f));
                uint normalWpCol = ImGui.GetColorU32(new Vector4(1.0f, 0.45f, 0.15f, 0.90f));

                Vector2 spawnScreen = WorldToScreen(new Vector2(
                    (ai.SpawnGridPosition.X + 0.5f) * tileSize,
                    (ai.SpawnGridPosition.Y + 0.5f) * tileSize));

                Vector2 prevScreen = spawnScreen;
                bool hasPrev = cfg.IncludeSpawnAsFirstWaypoint;

                if (cfg.IncludeSpawnAsFirstWaypoint)
                {
                    bool isSpawnCurrent = ai.PatrolCurrentWaypointIndex == 0;
                    drawList.AddCircleFilled(spawnScreen, 6f, isSpawnCurrent ? activeWpCol : routeCol);
                    drawList.AddText(spawnScreen + new Vector2(8f, -6f), routeCol, "WP #0 (Spawn)");
                }

                for (int i = 0; i < cfg.PatrolWaypoints.Count; i++)
                {
                    var wp = cfg.PatrolWaypoints[i];
                    Vector2 wpScreen = WorldToScreen(new Vector2(
                        (wp.GridPosition.X + 0.5f) * tileSize,
                        (wp.GridPosition.Y + 0.5f) * tileSize));

                    if (hasPrev)
                        drawList.AddLine(prevScreen, wpScreen, routeCol, 2.0f);

                    prevScreen = wpScreen;
                    hasPrev = true;

                    int logicalIdx = cfg.IncludeSpawnAsFirstWaypoint ? i + 1 : i;
                    bool isCurrentTarget = ai.PatrolCurrentWaypointIndex == logicalIdx;

                    drawList.AddCircleFilled(wpScreen, 7f, isCurrentTarget ? activeWpCol : normalWpCol);
                    drawList.AddText(wpScreen + new Vector2(9f, -7f),
                        isCurrentTarget ? activeWpCol : routeCol,
                        $"WP #{i + 1} ({wp.WaitTimeSeconds:0.0}s)");
                }

                if (cfg.PatrolLoopMode == NpcPatrolLoopMode.Loop && cfg.PatrolWaypoints.Count > 0)
                {
                    Vector2 firstScreen = cfg.IncludeSpawnAsFirstWaypoint
                        ? spawnScreen
                        : WorldToScreen(new Vector2(
                            (cfg.PatrolWaypoints[0].GridPosition.X + 0.5f) * tileSize,
                            (cfg.PatrolWaypoints[0].GridPosition.Y + 0.5f) * tileSize));
                    drawList.AddLine(prevScreen, firstScreen, ImGui.GetColorU32(new Vector4(0.35f, 0.85f, 1.0f, 0.6f)), 1.5f);
                }
            }

            if (_showAiPatrols && cfg.Mode == NpcAiMovementMode.FollowTarget)
            {
                Vector2 edgeScreen = WorldToScreen(npcCenterWorld + new Vector2(cfg.FollowStopDistancePixels, 0));
                float screenRadius = MathF.Abs(edgeScreen.X - npcCenterScreen.X);
                uint followCol = ImGui.GetColorU32(new Vector4(0.80f, 0.45f, 1.0f, 0.90f));
                drawList.AddCircle(npcCenterScreen, screenRadius, followCol, 24, 1.5f);
            }

            if (_showAiLivePaths)
            {
                if (ai.CurrentPath is { Count: > 0 })
                {
                    uint astarCol = ImGui.GetColorU32(new Vector4(0.25f, 0.95f, 1.0f, 0.90f));
                    Vector2 prevStep = npcCenterScreen;
                    for (int s = ai.CurrentPathIndex; s < ai.CurrentPath.Count; s++)
                    {
                        var cell = ai.CurrentPath[s];
                        Vector2 stepScreen = WorldToScreen(new Vector2((cell.X + 0.5f) * tileSize, (cell.Y + 0.5f) * tileSize));
                        drawList.AddLine(prevStep, stepScreen, astarCol, 2.0f);
                        drawList.AddCircleFilled(stepScreen, 3.5f, astarCol);
                        prevStep = stepScreen;
                    }
                }

                string status = ai.IsWaiting
                    ? $"[{cfg.Mode} - Wait {ai.WaitTimer:0.0}s]"
                    : $"[{cfg.Mode}]";
                Vector2 headScreen = WorldToScreen(transform.Position + new Vector2(0, -14f));
                drawList.AddText(headScreen, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.95f)), status);
            }
        });
    }


    private static void DrawComponentFieldsAndProperties(object comp, Type compType)
    {
        var fields = compType.GetFields(BindingFlags.Public | BindingFlags.Instance);
        foreach (var field in fields)
        {
            var val = field.GetValue(comp);
            ImGui.TextDisabled($"{field.Name}:");
            ImGui.SameLine();
            ImGui.Text(val?.ToString() ?? "null");
        }

        var props = compType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in props)
        {
            if (!prop.CanRead || prop.GetIndexParameters().Length > 0) continue;
            var val = prop.GetValue(comp);
            ImGui.TextDisabled($"{prop.Name}:");
            ImGui.SameLine();
            ImGui.Text(val?.ToString() ?? "null");
        }
    }
    
    partial void DisposeDebugTools()
    {
        if (_sdlEventFilter != null)
            SDL3.SDL.SDL_RemoveEventWatch(_sdlEventFilter, IntPtr.Zero);
        _debugImGuiRenderer?.Dispose();
    }
}