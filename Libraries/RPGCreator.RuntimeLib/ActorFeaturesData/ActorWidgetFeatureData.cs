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
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.RuntimeLib.ActorFeaturesData;

[TypeDiscriminator("rpgc", "sdk", "actor_features", "actor_widgets")]
[ActorFeature("Actor UI Widgets", "UI", "Attaches UI Widgets (.rui) to this Actor in World Space or Screen Space, automatically binding {self.*}.")]
public class ActorWidgetFeatureData : IActorFeatureData
{
    public List<ActorWidgetSlot> Slots { get; set; } = [];

    public void ApplyToEntity(World world, Entity entity)
    {
        if (Slots.Count == 0)
            return;

        // Clone slots per entity instance so runtime visibility is independent per spawned actor
        var runtimeSlots = new List<ActorWidgetSlot>(Slots.Count);
        foreach (var s in Slots)
        {
            runtimeSlots.Add(new ActorWidgetSlot
            {
                SlotName = s.SlotName,
                WidgetAssetId = s.WidgetAssetId,
                Space = s.Space,
                WorldPreviewBounds = s.WorldPreviewBounds,
                VisibleByDefault = s.VisibleByDefault,
                RuntimeIsVisible = s.VisibleByDefault
            });
        }

        world.Add(entity, new ActorWidgetComponent { Slots = runtimeSlots });
    }

    public void CollectDependencies(in List<Ulid> dependencies)
    {
        foreach (var s in Slots)
        {
            if (s.WidgetAssetId != Ulid.Empty)
                dependencies.Add(s.WidgetAssetId);
        }
    }
}