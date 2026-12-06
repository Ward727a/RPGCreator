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

using Arch.Core;
using Microsoft.Xna.Framework;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.RuntimeLib.ActorFeaturesData;

public enum NpcAiMovementMode : byte
{
    Stationary = 0,
    Patrol = 1,
    WanderInZone = 2,
    FollowTarget = 3
}

public enum NpcPatrolLoopMode : byte
{
    Loop = 0,
    PingPong = 1,
    Once = 2
}

public enum NpcFollowTargetType : byte
{
    Player = 0,
    SpecificActorInstance = 1
}

public class NpcPatrolWaypoint
{
    public Point GridPosition { get; set; }
    public float WaitTimeSeconds { get; set; } = 1.5f;
    public bool OverrideFacingOnArrival { get; set; } = true;
    public ActorDirection FacingOnArrival { get; set; } = ActorDirection.Down;
}

[TypeDiscriminator("rpgc","sdk","actor_features","ai_movement")]
[ActorFeature("AI Movement & Patrol", "AI", "Configures autonomous NPC movement: Patrol waypoints, Wander zone, or Follow target.")]
public class ActorAiMovementFeatureData : IActorFeatureData
{

    public NpcAiMovementMode Mode { get; set; } = NpcAiMovementMode.Stationary;
    
    #region StationarySettings
    public bool LookAroundPeriodically { get; set; } = true;
    public float LookAroundIntervalSeconds { get; set; } = 3.0f;
    #endregion
    
    #region PatrolSettings
    public NpcPatrolLoopMode PatrolLoopMode { get; set; } = NpcPatrolLoopMode.Loop;
    public bool IncludeSpawnAsFirstWaypoint { get; set; } = true;
    public float SpawnWaitTimeSeconds { get; set; } = 1.5f;
    public List<NpcPatrolWaypoint> PatrolWaypoints { get; set; } = [];
    #endregion
    
    #region WanderInZoneSettings
    public Rectangle WanderZoneGrid { get; set; } = new(0, 0, 5, 5);
    public float WanderMinWaitSeconds { get; set; } = 1.5f;
    public float WanderMaxWaitSeconds { get; set; } = 10.0f;
    #endregion
    
    #region FollowTargetSettings
    public NpcFollowTargetType FollowTargetType { get; set; } = NpcFollowTargetType.Player;
    public Ulid TargetActorInstanceId { get; set; } = Ulid.Empty;
    public float FollowStopDistancePixels { get; set; } = 36.0f;
    #endregion
    
    public void ApplyToEntity(World world, Entity entity)
    {
        world.Add(entity, new ActorAiMovementComponent()
        {
            Config = this,
            PatrolCurrentWaypointIndex = 0,
            PatrolDirectionStep = 1,
            WaitTimer = 0f,
            IsWaiting = false,
            HasInitializedSpawn = false
        });
    }

    public void CollectDependencies(in List<Ulid> dependencies)
    {
    }
}