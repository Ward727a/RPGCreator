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
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.RuntimeLib.ECS.Components;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/player_movement",
    "Player Movement (4/8-Directional)",
    ISceneSimulation.SystemPhase.Input,
    "Lets the player move their character around the map using keyboard or gamepad controls.",
    "Gameplay",
    isCore: false,
    disableWarning: "If disabled, the player will not be able to walk around the map using the default movement controls.")]
public class PlayerMovementSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    IKeyedActionManager keyedActionManager,
    GraphicsDevice graphicsDevice,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private readonly QueryDescription _playerQuery =
        new QueryDescription().WithAll<PlayerControlledFlag, ActorMovementComponent, TransformComponent>();

    private readonly QueryDescription _mapCollisionQuery =
        new QueryDescription().WithAll<MapCollisionGridComponent, WorldEntityFlag>();

    private readonly QueryDescription _actorColliderQuery =
        new QueryDescription().WithAll<ActorColliderComponent, TransformComponent>();

    private Texture2D _whitePixel = null!;

    public override void Initialize()
    {
        _whitePixel = new Texture2D(graphicsDevice, 1, 1);
        _whitePixel.SetData([Color.White]);
        _whitePixel.Name = "CollisionLayerWhitePixel";
    }
    
    public override void Update(in double t)
    {
        if ((engineState.Value.Mode & EngineModeFlags.Player) == 0)
            return;

        float dt = (float)t;

        Vector2 moveDir = new(
            keyedActionManager.GetAxis("move_horizontal"),
            keyedActionManager.GetAxis("move_vertical")
        );

        bool isRunHeld = keyedActionManager.IsActionPressed("run");

        World.Query(in _playerQuery, (Entity entity, ref ActorMovementComponent movement, ref TransformComponent transform) =>
        {
            if (!movement.AllowDiagonalMovement && moveDir.X != 0f && moveDir.Y != 0f)
                moveDir.Y = 0f;

            if (moveDir != Vector2.Zero)
            {
                moveDir = Vector2.Normalize(moveDir);
                movement.IsMoving = true;
                movement.IsRunning = movement.CanRun && isRunHeld;

                float speed = movement.IsRunning ? movement.RunSpeed : movement.WalkSpeed;
                movement.Velocity = moveDir * speed;
                movement.FacingDirection = ResolveDirection(moveDir);

                Vector2 delta = movement.Velocity * dt;

                // If the player has a solid collider, test X and Y movement against walls & other actors
                if (World.Has<ActorColliderComponent>(entity))
                {
                    var collider = World.Get<ActorColliderComponent>(entity);
                    if (collider.IsSolid)
                    {
                        Vector2 nextPosX = new(transform.Position.X + delta.X, transform.Position.Y);
                        if (!IsCollidingAt(entity, nextPosX, collider.LocalBounds))
                        {
                            transform.Position.X = nextPosX.X;
                        }

                        Vector2 nextPosY = new(transform.Position.X, transform.Position.Y + delta.Y);
                        if (!IsCollidingAt(entity, nextPosY, collider.LocalBounds))
                        {
                            transform.Position.Y = nextPosY.Y;
                        }

                        return;
                    }
                }

                transform.Position += delta;
            }
            else
            {
                movement.IsMoving = false;
                movement.IsRunning = false;
                movement.Velocity = Vector2.Zero;
            }
        });
    }

    private bool IsCollidingAt(Entity selfEntity, Vector2 worldPos, Rectangle localHitbox)
    {
        Rectangle playerBox = new(
            (int)MathF.Round(worldPos.X) + localHitbox.X,
            (int)MathF.Round(worldPos.Y) + localHitbox.Y,
            localHitbox.Width,
            localHitbox.Height);

        bool hitMap = false;
        World.Query(in _mapCollisionQuery, (Entity entity, ref MapCollisionGridComponent grid) =>
        {
            if (grid.Intersects(playerBox))
                hitMap = true;
        });
        
        if (hitMap)
            return true;

        bool hitActor = false;
        World.Query(in _actorColliderQuery, (Entity other, ref ActorColliderComponent otherCol, ref TransformComponent otherTrans) =>
        {
            if (hitActor || other == selfEntity || !otherCol.IsSolid)
                return;

            Rectangle otherBox = new(
                (int)MathF.Round(otherTrans.Position.X) + otherCol.LocalBounds.X,
                (int)MathF.Round(otherTrans.Position.Y) + otherCol.LocalBounds.Y,
                otherCol.LocalBounds.Width,
                otherCol.LocalBounds.Height);

            if (playerBox.Intersects(otherBox))
                hitActor = true;
        });

        return hitActor;
    }

    private static ActorDirection ResolveDirection(Vector2 dir)
    {
        if (dir.X < -0.3f && dir.Y < -0.3f) return ActorDirection.UpLeft;
        if (dir.X > 0.3f && dir.Y < -0.3f) return ActorDirection.UpRight;
        if (dir.X < -0.3f && dir.Y > 0.3f) return ActorDirection.DownLeft;
        if (dir.X > 0.3f && dir.Y > 0.3f) return ActorDirection.DownRight;

        if (MathF.Abs(dir.X) > MathF.Abs(dir.Y))
            return dir.X < 0f ? ActorDirection.Left : ActorDirection.Right;

        return dir.Y < 0f ? ActorDirection.Up : ActorDirection.Down;
    }
}