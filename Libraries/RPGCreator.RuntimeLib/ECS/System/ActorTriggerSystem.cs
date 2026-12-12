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

using System.Text.Json;
using Arch.Buffer;
using Arch.Core;
using Fluxor;
using Microsoft.Xna.Framework;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.GameUI.Events.Actions;
using RPGCreator.SDK.GameUI.Events.Contexts;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;
using RPGCreator.Shared.Types;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/actor_trigger",
    "Interaction & Trigger Zones",
    ISceneSimulation.SystemPhase.Logic,
    "Detects when the player enters a zone or presses the Interact key in front of an NPC, chest, or door.",
    "Gameplay",
    isCore: false,
    disableWarning: "If disabled, OnEnter, OnExit, and OnInteract zones on NPCs and objects will stop triggering events.")]
public class ActorTriggerSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    IKeyedActionManager keyedActionManager,
    IGuiActionRegistry actionRegistry,
    ISerializerService serializerService,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private readonly QueryDescription _triggerEntitiesQuery =
        new QueryDescription().WithAll<ActorTriggerComponent, TransformComponent>();

    private readonly QueryDescription _candidatesQuery =
        new QueryDescription().WithAll<TransformComponent, ActorColliderComponent>();

    private bool _wasInteractDown;

    public override void Update(in double t)
    {
        if ((engineState.Value.Mode & EngineModeFlags.Player) == 0)
            return;

        bool interactDown = keyedActionManager.IsActionPressed("interact");
        bool interactJustPressed = interactDown && !_wasInteractDown;
        _wasInteractDown = interactDown;

        World.Query(in _triggerEntitiesQuery,
            (Entity selfEntity, ref ActorTriggerComponent triggerComp, ref TransformComponent selfTransform) =>
            {
                if (triggerComp.Zones == null || triggerComp.Zones.Count == 0)
                    return;

                for (int z = 0; z < triggerComp.Zones.Count; z++)
                {
                    var zone = triggerComp.Zones[z];
                    var overlaps = triggerComp.ActiveOverlapsPerZone[z];

                    Rectangle worldZoneBox = new(
                        (int)MathF.Round(selfTransform.Position.X) + zone.LocalBounds.X,
                        (int)MathF.Round(selfTransform.Position.Y) + zone.LocalBounds.Y,
                        zone.LocalBounds.Width,
                        zone.LocalBounds.Height);
                    
                    var selfPos = selfTransform.Position;

                    World.Query(in _candidatesQuery,
                        (Entity otherEntity, ref TransformComponent otherTransform, ref ActorColliderComponent otherCol) =>
                        {
                            if (otherEntity == selfEntity)
                                return;

                            if (zone.Filter == ActorTriggerFilterType.PlayerOnly && !World.Has<PlayerControlledFlag>(otherEntity))
                                return;

                            Rectangle otherWorldBox = new(
                                (int)MathF.Round(otherTransform.Position.X) + otherCol.LocalBounds.X,
                                (int)MathF.Round(otherTransform.Position.Y) + otherCol.LocalBounds.Y,
                                otherCol.LocalBounds.Width,
                                otherCol.LocalBounds.Height);

                            bool isOverlapping = worldZoneBox.Intersects(otherWorldBox);
                            bool wasOverlapping = overlaps.Contains(otherEntity);

                            if (isOverlapping && !wasOverlapping)
                            {
                                overlaps.Add(otherEntity);
                                if (zone.EventType == ActorTriggerEventType.OnEnter)
                                {
                                    TriggerZoneAction(selfEntity, otherEntity, selfPos, otherTransform.Position, zone);
                                }
                            }
                            else if (!isOverlapping && wasOverlapping)
                            {
                                overlaps.Remove(otherEntity);
                                if (zone.EventType == ActorTriggerEventType.OnExit)
                                {
                                    TriggerZoneAction(selfEntity, otherEntity, selfPos, otherTransform.Position, zone);
                                }
                            }
                            else if (isOverlapping && interactJustPressed && zone.EventType == ActorTriggerEventType.OnInteract)
                            {
                                TriggerZoneAction(selfEntity, otherEntity, selfPos, otherTransform.Position, zone);
                            }
                        });
                }
            });
    }

    private void TriggerZoneAction(
        Entity selfEntity,
        Entity otherEntity,
        Vector2 selfPos,
        Vector2 otherPos,
        ActorTriggerZone zone)
    {
        if (zone.FaceTargetOnTrigger && World.Has<ActorMovementComponent>(selfEntity))
        {
            ref var move = ref World.Get<ActorMovementComponent>(selfEntity);
            var diff = otherPos - selfPos;
            if (MathF.Abs(diff.X) > MathF.Abs(diff.Y))
                move.FacingDirection = diff.X < 0f ? ActorDirection.Left : ActorDirection.Right;
            else
                move.FacingDirection = diff.Y < 0f ? ActorDirection.Up : ActorDirection.Down;
        }

        if (zone.ActionUrn == URN.Empty)
            return;

        var action = GetOrInstantiateAction(zone);
        if (action == null)
            return;

        var ctx = new EntityTriggerEventContext(World, selfEntity, otherEntity);
        if (action.Match(ctx))
        {
            action.Execute(ctx);
        }
    }

    private IGuiAction? GetOrInstantiateAction(ActorTriggerZone zone)
    {
        if (zone.CachedActionInstance != null)
            return zone.CachedActionInstance;

        var res = actionRegistry.CreateAction(zone.ActionUrn);
        if (res.IsFailure)
            return null;

        var instance = res.Value;
        if (instance is IHasControlProperties hasProps && zone.ActionProperties.Count > 0)
        {
            foreach (var prop in hasProps.GetEditableProperties())
            {
                if (zone.ActionProperties.TryGetValue(prop.Name, out var jsonElem))
                {
                    var val = jsonElem.Deserialize(prop.Type, serializerService.JsonOptions);
                    if (val != null)
                        prop.Set(val);
                }
            }
        }

        zone.CachedActionInstance = instance;
        return instance;
    }
}