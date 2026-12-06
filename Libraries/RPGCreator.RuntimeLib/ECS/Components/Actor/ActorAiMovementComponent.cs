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

using Microsoft.Xna.Framework;
using RPGCreator.RuntimeLib.ActorFeaturesData;

namespace RPGCreator.RuntimeLib.ECS.Components.Actor;

public struct ActorAiMovementComponent
{
    public ActorAiMovementFeatureData Config;

    public bool HasInitializedSpawn;
    public Point SpawnGridPosition;
    
    public bool IsWaiting;
    public float WaitTimer;
    public float StuckTimer;
    
    #region Patrol State
    public int PatrolCurrentWaypointIndex;
    public int PatrolDirectionStep;
    #endregion
    
    #region WanderState
    public bool HasWanderDestination;
    public Point WanderTargetGrid;
    public float WanderWaitTimer;
    #endregion
    
    #region A* Pathfinding State
    public List<Point>? CurrentPath;
    public int CurrentPathIndex;
    public Point LastPathGoalCell;
    public float RepathTimer;
    #endregion
}