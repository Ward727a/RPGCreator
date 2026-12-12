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
using Fluxor;
using Microsoft.Xna.Framework;
using RPGCreator.RuntimeLib.MethodsExtension;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/actor_widget",
    "Actor Floating UI Widgets",
    ISceneSimulation.SystemPhase.PostPhysics,
    "Displays and moves UI widgets attached to actors (such as speech bubbles, health bars, or floating names).",
    "UI",
    isCore: false)]
public class ActorWidgetSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    IUiManager uiManager,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private readonly QueryDescription _widgetActorsQuery =
        new QueryDescription().WithAll<ActorWidgetComponent, TransformComponent>();

    private readonly QueryDescription _cameraQuery =
        new QueryDescription().WithAll<CameraComponent>();

    public override void Update(in double t)
    {
        if ((engineState.Value.Mode & EngineModeFlags.Player) == 0)
            return;

        var viewMatrix = Matrix.Identity;
        World.Query(in _cameraQuery, (ref CameraComponent cam) =>
        {
            if (cam.IsActive)
                viewMatrix = cam.ViewMatrix;
        });

        World.Query(in _widgetActorsQuery, (Entity entity, ref ActorWidgetComponent widgetComp, ref TransformComponent transform) =>
        {
            if (widgetComp.Slots == null) return;

            for (var s = 0; s < widgetComp.Slots.Count; s++)
            {
                var slot = widgetComp.Slots[s];
                if (slot.WidgetAssetId == Ulid.Empty)
                    continue;

                // Spawn controls lazily when the slot becomes visible for the first time
                if (slot is { RuntimeIsVisible: true } && (slot.RuntimeInstance == null))
                {
                    slot.RuntimeInstance = uiManager.OpenWidget(slot.WidgetAssetId, entity);
                }

                
                if (slot.RuntimeInstance == null)
                    continue;

                if (!uiManager.IsWidgetOpen(slot.RuntimeInstance.InstanceId))
                {
                    slot.RuntimeIsVisible = false;
                    slot.RuntimeInstance = null;
                    continue;
                }
                
                slot.RuntimeInstance.IsVisible = slot.RuntimeIsVisible;

                if (slot.RuntimeIsVisible && slot.Space == ActorWidgetSpaceMode.WorldSpace)
                {
                    var worldAnchor = transform.Position +
                                      new Vector2(slot.WorldPreviewBounds.X, slot.WorldPreviewBounds.Y);
                    var screenXna = Microsoft.Xna.Framework.Vector2.Transform(worldAnchor.ToXnaFast(), viewMatrix);

                    slot.RuntimeInstance.ScreenOffset = screenXna.ToNumericFast();
                }
            }
        });
    }
}
