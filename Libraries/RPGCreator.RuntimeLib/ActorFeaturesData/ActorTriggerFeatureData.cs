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
using System.Text.Json.Serialization;
using Arch.Core;
using Microsoft.Xna.Framework;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.GameUI.Events.Actions;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.RuntimeLib.ActorFeaturesData;


public enum ActorTriggerEventType : byte
{
    /// <summary>
    /// Triggered when the player is inside the zone and presses the 'interact' key.
    /// </summary>
    OnInteract = 0,

    /// <summary>
    /// Triggered once as soon as an actor enters the zone.
    /// </summary>
    OnEnter = 1,

    /// <summary>
    /// Triggered once when an actor exits the zone.
    /// </summary>
    OnExit = 2
}

public enum ActorTriggerFilterType : byte
{
    PlayerOnly = 0,
    AnySolidActor = 1
}

public class ActorTriggerZone
{
    public string Name { get; set; } = "Interact Zone";
    public Rectangle LocalBounds { get; set; } = new(-8, -8, 48, 48);
    public ActorTriggerEventType EventType { get; set; } = ActorTriggerEventType.OnInteract;
    public ActorTriggerFilterType Filter { get; set; } = ActorTriggerFilterType.PlayerOnly;
    public bool FaceTargetOnTrigger { get; set; } = true;

    public URN ActionUrn { get; set; } = URN.Empty;
    public Dictionary<string, JsonElement> ActionProperties { get; set; } = new();

    [JsonIgnore]
    public IGuiAction? CachedActionInstance { get; set; }
}

public struct ActorTriggerComponent
{
    public List<ActorTriggerZone> Zones;
    public HashSet<Entity>[] ActiveOverlapsPerZone;
}

[TypeDiscriminator("rpgc", "sdk", "actor_features", "trigger_zones")]
[ActorFeature("Trigger & Interaction Zones", "Events", "Passable detection and interaction boxes around the actor that execute Actions or Blueprints.")]
public class ActorTriggerFeatureData : IActorFeatureData
{
    public List<ActorTriggerZone> Zones { get; set; } =
    [
        new ActorTriggerZone
        {
            Name = "Interact Zone",
            LocalBounds = new Rectangle(-8, -8, 48, 48),
            EventType = ActorTriggerEventType.OnInteract
        }
    ];

    public void ApplyToEntity(World world, Entity entity)
    {
        if (Zones.Count == 0)
            return;

        var overlaps = new HashSet<Entity>[Zones.Count];
        for (int i = 0; i < overlaps.Length; i++)
            overlaps[i] = [];

        world.Add(entity, new ActorTriggerComponent
        {
            Zones = Zones,
            ActiveOverlapsPerZone = overlaps
        });
    }

    public void CollectDependencies(in List<Ulid> dependencies)
    {
    }
}