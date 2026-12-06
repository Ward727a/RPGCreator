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
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Services.Map;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;

public record MapActorEntry(
    ActorLayer OwningLayer,
    ActorSpawnData SpawnData,
    ActorDefinition Definition,
    ActorAiMovementFeatureData? AiFeature);

[EditorUiModel]
public class NpcAiEditorModel
{
    public List<MapActorEntry> MapActors = [];
    public int SelectedActorEntryIndex = -1;
    public int SelectedWaypointIndex = -1;

    // Map Preview Canvas state
    public float MapZoom = 1.5f;
    public Vector2 MapPan = new(32f, 32f);
    public bool ShowAllOtherNpcPathsDimmed = true;
    public bool ShowMapCollisions = true;

    // Dragging state on the Map Preview
    public bool IsDraggingWaypoint = false;
    public bool IsDraggingWanderZone = false;
    public Point WanderZoneDragStartGrid = Point.Zero;

    // Bound textures cache for drawing the map & actor icons inside the preview
    public Dictionary<Ulid, ImTextureRef?> BoundTexturesByResourceId = [];
    public Dictionary<string, ImTextureRef?> BoundTexturesByPath = [];
}
