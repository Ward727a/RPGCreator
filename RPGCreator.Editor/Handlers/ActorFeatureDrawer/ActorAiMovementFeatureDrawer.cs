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
using Hexa.NET.ImGui;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.SDK.ActorFeatures;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.Handlers.ActorFeatureDrawer;

[ActorFeatureDrawer(typeof(ActorAiMovementFeatureData))]
public class ActorAiMovementFeatureDrawer : IActorFeatureDrawer<ActorAiMovementFeatureData>
{
    public bool Draw(ActorAiMovementFeatureData feature)
    {
        bool changed = false;

        var mode = feature.Mode;
        if (ImGui.BeginCombo("AI Mode", mode.ToString()))
        {
            foreach (var enumMode in Enum.GetValues<NpcAiMovementMode>())
            {
                if (ImGui.Selectable(enumMode.ToString(), enumMode == mode))
                {
                    feature.Mode = enumMode;
                    changed = true;
                }
            }
            
            ImGui.EndCombo();
        }
        
        ImGui.TextDisabled("Tip: Use the 'NPC AI & Patrol Designer' on the Actor Layer\n" +
                           "to visually place waypoints and wander zones on the map!");
        
        return changed;
    }
}