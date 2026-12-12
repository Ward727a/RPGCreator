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
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.ECS.Components;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.RuntimeLib.Navigation;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.ECS;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.States;
using RPGCreator.Shared.Enums;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.RuntimeLib.ECS.System;

[EcsSystem(
    "rpgc://ecs_system/npc_ai_movement",
    "NPC AI Movement & Patrols",
    ISceneSimulation.SystemPhase.Logic,
    "Moves NPCs automatically along patrol routes, inside wander zones, or towards a target using A* pathfinding.",
    "AI",
    isCore: false)]
public class NpcAiMovementSystem(
    World world,
    CommandBuffer commandBuffer,
    ISceneRender sceneRender,
    IState<EngineState> engineState) : RpgcBaseSystem(world, commandBuffer, sceneRender)
{
    private const int TileSize = 32;

    private readonly QueryDescription _aiQuery =
        new QueryDescription().WithAll<ActorAiMovementComponent, ActorMovementComponent, TransformComponent>()
            .WithNone<PlayerControlledFlag>();

    private readonly QueryDescription _playerQuery =
        new QueryDescription().WithAll<TransformComponent, PlayerControlledFlag>();

    private readonly QueryDescription _actorInstancesQuery =
        new QueryDescription().WithAll<ActorInstanceComponent, TransformComponent>();

    private readonly QueryDescription _mapCollisionQuery =
        new QueryDescription().WithAll<MapCollisionGridComponent, WorldEntityFlag>();

    private readonly QueryDescription _actorColliderQuery =
        new QueryDescription().WithAll<ActorColliderComponent, TransformComponent>();

    private bool _hasMapGrid;
    private MapCollisionGridComponent _mapGrid;

    public override void BeforeUpdate(in double t)
    {
        _hasMapGrid = false;
        World.Query(in _mapCollisionQuery, (ref MapCollisionGridComponent grid) =>
        {
            _hasMapGrid = true;
            _mapGrid = grid;
        });
    }

    public override void Update(in double t)
    {
        if (!engineState.Value.Mode.HasFlag(EngineModeFlags.Player))
            return;

        float dt = (float)t;
        if (dt <= 0f) return;

        World.Query(in _aiQuery,
            (Entity Entity, ref ActorAiMovementComponent ai, ref ActorMovementComponent move,
                ref TransformComponent transform) =>
            {
                if (ai.Config == null)
                    return;

                if (!ai.HasInitializedSpawn)
                {
                    ai.HasInitializedSpawn = true;
                    ai.SpawnGridPosition = WorldToCell(transform.Position);
                    ai.PatrolDirectionStep = 1;
                    ai.CurrentPath ??= [];
                    ai.LastPathGoalCell = new Point(-9999, -9999);
                }

                switch (ai.Config.Mode)
                {
                    case NpcAiMovementMode.Stationary:
                        UpdateStationary(ref ai, ref move, dt);
                        break;
                    case NpcAiMovementMode.Patrol:
                        UpdatePatrol(Entity, ref ai, ref move, ref transform, dt);
                        break;
                    case NpcAiMovementMode.WanderInZone:
                        UpdateWander(Entity, ref ai, ref move, ref transform, dt);
                        break;
                    case NpcAiMovementMode.FollowTarget:
                        UpdateFollow(Entity, ref ai, ref move, ref transform, dt);
                        break;
                }
            });
    }


    private readonly ActorDirection[] _cardinal = [ActorDirection.Down, ActorDirection.Left, ActorDirection.Up, ActorDirection.Right];
    private void UpdateStationary(ref ActorAiMovementComponent ai, ref ActorMovementComponent move, float dt)
    {
        move.IsMoving = false;
        move.IsRunning = false;
        move.Velocity = Vector2.Zero;

        if (!ai.Config.LookAroundPeriodically)
            return;

        ai.WaitTimer += dt;
        if (ai.WaitTimer >= Math.Max(0.5f, ai.Config.LookAroundIntervalSeconds))
        {
            ai.WaitTimer = 0f;
            move.FacingDirection = _cardinal[Random.Shared.Next(_cardinal.Length)];
        }
    }

    private void UpdatePatrol(Entity entity, ref ActorAiMovementComponent ai, ref ActorMovementComponent move,
        ref TransformComponent transform, float dt)
    {
        var cfg = ai.Config;

        int totalPoints = cfg.PatrolWaypoints.Count + (cfg.IncludeSpawnAsFirstWaypoint ? 1 : 0);
        if (totalPoints == 0)
        {
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;
            return;
        }
        
        ai.PatrolCurrentWaypointIndex = Math.Clamp(ai.PatrolCurrentWaypointIndex, 0, totalPoints - 1);

        Point targetGrid;
        float waitDuration;
        bool overrideFacing;
        ActorDirection arrivalFacing;

        if (cfg.IncludeSpawnAsFirstWaypoint && ai.PatrolCurrentWaypointIndex == 0)
        {
            targetGrid = ai.SpawnGridPosition;
            waitDuration = cfg.SpawnWaitTimeSeconds;
            overrideFacing = false;
            arrivalFacing = move.FacingDirection;
        }
        else
        {
            int waypointIndex = cfg.IncludeSpawnAsFirstWaypoint
                ? ai.PatrolCurrentWaypointIndex - 1
                : ai.PatrolCurrentWaypointIndex;
            var waypointData = cfg.PatrolWaypoints[Math.Clamp(waypointIndex, 0, cfg.PatrolWaypoints.Count - 1)];
            
            targetGrid = waypointData.GridPosition;
            waitDuration = waypointData.WaitTimeSeconds;
            overrideFacing = waypointData.OverrideFacingOnArrival;
            arrivalFacing = waypointData.FacingOnArrival;
        }

        if (ai.IsWaiting)
        {
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;
            ai.WaitTimer -= dt;
            if (ai.WaitTimer <= 0)
            {
                ai.IsWaiting = false;
                AdvanceWaypointIndex(ref ai, totalPoints);
            }

            return;
        }

        if (MoveAlongPathTowardsCell(entity, ref ai, ref move, ref transform, targetGrid, dt,
                out bool unreachableOrBlocked))
        {
            transform.Position = new Vector2(targetGrid.X * TileSize, targetGrid.Y * TileSize);
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;

            if (overrideFacing)
                move.FacingDirection = arrivalFacing;

            if (waitDuration > 0f)
            {
                ai.IsWaiting = true;
                ai.WaitTimer = waitDuration;
            }
            else
            {
                AdvanceWaypointIndex(ref ai, totalPoints);
            }
        } else if (unreachableOrBlocked)
        {
            ai.StuckTimer += dt;
            if (ai.StuckTimer > 0.8f)
            {
                ai.StuckTimer = 0f;
                AdvanceWaypointIndex(ref ai, totalPoints);
            }
        }
    }

    private static void AdvanceWaypointIndex(ref ActorAiMovementComponent ai, int totalPoints)
    {
        ai.LastPathGoalCell = new Point(-9999, -9999);
        if (totalPoints <= 1)
            return;

        switch (ai.Config.PatrolLoopMode)
        {
            case NpcPatrolLoopMode.Loop:
                ai.PatrolCurrentWaypointIndex = (ai.PatrolCurrentWaypointIndex + 1) % totalPoints;
                break;
            case NpcPatrolLoopMode.PingPong:
                int nextPoint = ai.PatrolCurrentWaypointIndex + ai.PatrolDirectionStep;
                if (nextPoint >= totalPoints)
                {
                    ai.PatrolDirectionStep = -1;
                    nextPoint = totalPoints - 2;
                } else if (nextPoint < 0)
                {
                    ai.PatrolDirectionStep = 1;
                    nextPoint = 1;
                }

                ai.PatrolCurrentWaypointIndex = Math.Clamp(nextPoint, 0, totalPoints - 1);
                break;
            
            case NpcPatrolLoopMode.Once:
                if (ai.PatrolCurrentWaypointIndex < totalPoints - 1)
                    ai.PatrolCurrentWaypointIndex++;
                break;
        }
    }

    private void UpdateWander(Entity entity, ref ActorAiMovementComponent ai, ref ActorMovementComponent move,
        ref TransformComponent transform, float dt)
    {
        var cfg = ai.Config;

        if (ai.IsWaiting)
        {
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;
            ai.WaitTimer -= dt;
            if (ai.WaitTimer <= 0f)
                ai.IsWaiting = false;
            return;
        }

        if (!ai.HasWanderDestination)
        {
            Rectangle zone = cfg.WanderZoneGrid;
            if (zone.Width <= 0 || zone.Height <= 0)
            {
                zone = new Rectangle(ai.SpawnGridPosition.X - 2, ai.SpawnGridPosition.Y - 2, 5, 5);
            }

            Rectangle hitbox = GetEntityHitbox(entity);
            bool foundWalkable = false;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                Point candidate = new(
                    Random.Shared.Next(zone.Left, zone.Right),
                    Random.Shared.Next(zone.Top, zone.Bottom));

                if (!_hasMapGrid || MapPathfinder.IsCellWalkable(in _mapGrid, candidate, hitbox))
                {
                    ai.WanderTargetGrid = candidate;
                    foundWalkable = true;
                    break;
                }
            }

            if (!foundWalkable)
            {
                PickNextWanderWait(ref ai, ref move);
                return;
            }

            ai.HasWanderDestination = true;
            ai.LastPathGoalCell = new Point(-9999, -9999);
            ai.StuckTimer = 0f;
        }

        if (MoveAlongPathTowardsCell(entity, ref ai, ref move, ref transform, ai.WanderTargetGrid, dt, out bool blocked))
        {
            transform.Position = new Vector2(ai.WanderTargetGrid.X * TileSize, ai.WanderTargetGrid.Y * TileSize);
            PickNextWanderWait(ref ai, ref move);
        } else if (blocked)
        {
            PickNextWanderWait(ref ai, ref move);
        }
    }

    private static void PickNextWanderWait(ref ActorAiMovementComponent ai, ref ActorMovementComponent move)
    {
        move.IsMoving = false;
        move.Velocity = Vector2.Zero;
        ai.HasWanderDestination = false;
        ai.IsWaiting = true;
        ai.LastPathGoalCell = new Point(-9999, -9999);
        float minW = Math.Max(0.1f, ai.Config.WanderMinWaitSeconds);
        float maxW = Math.Max(minW, ai.Config.WanderMaxWaitSeconds);
        ai.WaitTimer = minW + (float)Random.Shared.NextDouble() * (maxW - minW);
    }

    private void UpdateFollow(Entity entity, ref ActorAiMovementComponent ai, ref ActorMovementComponent move,
        ref TransformComponent transform, float dt)
    {
        Vector2? targetPos = null;

        if (ai.Config.FollowTargetType == NpcFollowTargetType.Player)
        {
            World.Query(in _playerQuery, (ref TransformComponent playerTransform) =>
            {
                targetPos = playerTransform.Position;
            });
        } else if (ai.Config.TargetActorInstanceId != Ulid.Empty)
        {
            Ulid wantedId = ai.Config.TargetActorInstanceId;
            World.Query(in _actorInstancesQuery,
                (ref ActorInstanceComponent instance, ref TransformComponent instanceTransform) =>
                {
                    if (instance.InstanceId == wantedId)
                        targetPos = instanceTransform.Position;
                });
        }

        if (!targetPos.HasValue)
        {
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;
            return;
        }

        float stopDist = Math.Max(8f, ai.Config.FollowStopDistancePixels);
        if (Vector2.Distance(transform.Position, targetPos.Value) <= stopDist)
        {
            move.IsMoving = false;
            move.Velocity = Vector2.Zero;
            return;
        }

        ai.RepathTimer -= dt;
        
        Point goalCell = WorldToCell(targetPos.Value);
        if (ai.RepathTimer <= 0f && ai.LastPathGoalCell != goalCell)
        {
            ai.RepathTimer = 0.25f;
        } else if (ai.CurrentPath is { Count: > 0 })
        {
            goalCell = ai.LastPathGoalCell;
        }
        
        MoveAlongPathTowardsCell(entity, ref ai, ref move, ref transform, goalCell, dt, out _);
    }


    private bool MoveAlongPathTowardsCell(
        Entity selfEntity,
        ref ActorAiMovementComponent ai,
        ref ActorMovementComponent move,
        ref TransformComponent transform,
        Point goalCell,
        float dt,
        out bool unreachableOrBlocked)
    {
        unreachableOrBlocked = false;

        ai.CurrentPath ??= [];

        Point currentCell = WorldToCell(transform.Position);

        if (_hasMapGrid && ai.LastPathGoalCell != goalCell)
        {
            ai.LastPathGoalCell = goalCell;
            ai.CurrentPathIndex = 0;

            Rectangle hitBox = GetEntityHitbox(selfEntity);
            if (!MapPathfinder.TryFindPath(in _mapGrid, currentCell, goalCell, hitBox, move.AllowDiagonalMovement,
                    ai.CurrentPath))
            {
                unreachableOrBlocked = true;
                move.IsMoving = false;
                move.Velocity = Vector2.Zero;
                return false;
            }
        }

        Point nextStepCell = (ai.CurrentPath.Count > 0 && ai.CurrentPathIndex < ai.CurrentPath.Count)
            ? ai.CurrentPath[ai.CurrentPathIndex]
            : goalCell;

        Vector2 stepWorldPos = new(nextStepCell.X * TileSize, nextStepCell.Y * TileSize);
        if (MoveTowardsWorldPoint(selfEntity, ref move, ref transform, stepWorldPos, 2f, dt, out bool wasBlocked))
        {
            if (ai.CurrentPathIndex < ai.CurrentPath.Count - 1)
            {
                ai.CurrentPathIndex++;
                return false;
            }

            return true;
        }

        if (wasBlocked)
        {
            ai.LastPathGoalCell = new Point(-9999, -9999);
            unreachableOrBlocked = true;
        }

        return false;
    }

    private bool MoveTowardsWorldPoint(
        Entity selfEntity,
        ref ActorMovementComponent move,
        ref TransformComponent transform,
        Vector2 targetWorldPos,
        float stopDistance,
        float dt,
        out bool wasBlocked)
    {
        wasBlocked = false;
        Vector2 diff = targetWorldPos - transform.Position;
        var dist = diff.Length();

        if (dist <= stopDistance)
            return true;

        Vector2 dir = diff / dist;

        move.FacingDirection = ResolveDirection(dir);
        move.IsMoving = true;
        move.IsRunning = false;

        float step = MathF.Min(move.WalkSpeed * dt, dist);
        Vector2 delta = dir * step;
        move.Velocity = dir * move.WalkSpeed;

        if (World.Has<ActorColliderComponent>(selfEntity))
        {
            var col = World.Get<ActorColliderComponent>(selfEntity);
            if (col.IsSolid)
            {
                bool movedX = false;
                bool movedY = false;
                
                Vector2 nextX = new(transform.Position.X + delta.X, transform.Position.Y);
                if (!IsCollidingAt(selfEntity, nextX, col.LocalBounds))
                {
                    transform.Position.X = nextX.X;
                    movedX = true;
                }
                
                Vector2 nextY = new(transform.Position.X, transform.Position.Y + delta.Y);
                if (!IsCollidingAt(selfEntity, nextY, col.LocalBounds))
                {
                    transform.Position.Y = nextY.Y;
                    movedY = true;
                }

                if (!movedX && !movedY)
                {
                    wasBlocked = true;
                    move.IsMoving = false;
                }

                return false;
            }
        }

        transform.Position += delta;
        return false;
    }
    
    private Rectangle GetEntityHitbox(Entity entity)
    {
        if (World.Has<ActorColliderComponent>(entity))
        {
            var col = World.Get<ActorColliderComponent>(entity);
            if (col.IsSolid)
                return col.LocalBounds;
        }
        return new Rectangle(4, 16, 24, 16);
    }
    
    private bool IsCollidingAt(Entity selfEntity, Vector2 worldPos, Rectangle localHitbox)
    {
        Rectangle box = new(
            (int)MathF.Round(worldPos.X) + localHitbox.X,
            (int)MathF.Round(worldPos.Y) + localHitbox.Y,
            localHitbox.Width,
            localHitbox.Height);

        if (_hasMapGrid && _mapGrid.Intersects(box))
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

            if (box.Intersects(otherBox))
                hitActor = true;
        });

        return hitActor;
    }

    
    private static Point WorldToCell(Vector2 worldPos) => new(
        (int)MathF.Round(worldPos.X / TileSize),
        (int)MathF.Round(worldPos.Y / TileSize));

    private static ActorDirection ResolveDirection(Vector2 dir)
    {
        if (MathF.Abs(dir.X) > MathF.Abs(dir.Y))
            return dir.X < 0f ? ActorDirection.Left : ActorDirection.Right;
        return dir.Y < 0f ? ActorDirection.Up : ActorDirection.Down;
    }
}