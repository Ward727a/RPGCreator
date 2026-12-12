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
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/camera",
    "2D Camera Tracking",
    ISceneSimulation.SystemPhase.PostPhysics,
    "Moves the game view and follows the active target (such as the player) across the map.",
    "Core",
    isCore: true,
    disableWarning: "If disabled, the game camera will stop updating and will not follow the player.")]
public class CameraSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    GraphicsDevice graphicsDevice,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private readonly QueryDescription _cameraQuery =
        new QueryDescription().WithAll<CameraComponent, TransformComponent>();

    private readonly QueryDescription _playerQuery =
        new QueryDescription().WithAll<PlayerControlledFlag, TransformComponent>();

    public override void Update(in double t)
    {
        var dt = (float)t;
        var isPlayerMode = (engineState.Value.Mode & EngineModeFlags.Player) != 0;

        // Find the player entity if we are in Player mode
        var playerEntity = Entity.Null;
        var playerCenter = Vector2.Zero;

        if (isPlayerMode)
        {
            World.Query(in _playerQuery, (Entity entity, ref TransformComponent playerTransform) =>
            {
                if (playerEntity == Entity.Null)
                {
                    playerEntity = entity;
                    playerCenter = playerTransform.Position + new Vector2(playerTransform.Size.X * 0.5f, playerTransform.Size.Y * 0.5f);
                }
            });
        }

        var viewport = graphicsDevice.Viewport;
        var currentViewportSize = new Vector2(viewport.Width, viewport.Height);

        World.Query(in _cameraQuery, (ref CameraComponent camera, ref TransformComponent camTransform) =>
        {
            if (!camera.IsActive)
                return;

            camera.ViewportSize = currentViewportSize;

            if (isPlayerMode && playerEntity != Entity.Null)
            {
                camera.IsFollowingEntity = true;
                camera.FollowedEntity = playerEntity;

                // Smooth camera follow towards player center (offset by half viewport so player is centered on screen)
                Vector2 targetTopLeft = playerCenter - camera.Origin + camera.Offset;
                camTransform.Position = Vector2.Lerp(camTransform.Position, targetTopLeft, Math.Clamp(dt * 12f, 0f, 1f));
            }
            else if (camera.IsFollowingEntity && camera.FollowedEntity != Entity.Null && World.IsAlive(camera.FollowedEntity) && World.Has<TransformComponent>(camera.FollowedEntity))
            {
                var targetTransform = World.Get<TransformComponent>(camera.FollowedEntity);
                Vector2 targetCenter = targetTransform.Position + new Vector2(targetTransform.Size.X * 0.5f, targetTransform.Size.Y * 0.5f);
                camTransform.Position = targetCenter - camera.Origin + camera.Offset;
            }

            // Recompute ViewMatrix and world-space BoundingBox every frame
            camera.ViewMatrix = CameraComponent.GetViewMatrix(in camera, in camTransform);

            float invZoom = camera.Zoom > 0.001f ? 1f / camera.Zoom : 1f;
            int viewW = (int)MathF.Ceiling(camera.ViewportSize.X * invZoom);
            int viewH = (int)MathF.Ceiling(camera.ViewportSize.Y * invZoom);

            camera.BoundingBox = new Rectangle(
                (int)MathF.Floor(camTransform.Position.X),
                (int)MathF.Floor(camTransform.Position.Y),
                viewW,
                viewH);
        });
    }
}
