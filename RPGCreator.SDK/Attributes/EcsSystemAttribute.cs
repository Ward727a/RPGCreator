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

using RPGCreator.SDK.Scenes;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[EngineAttr]
public class EcsSystemAttribute(
    string urn,
    string displayName,
    ISceneSimulation.SystemPhase phase,
    string description,
    string category,
    bool isCore = false,
    string? disableWarning = null) : Attribute
{
    public URN Urn { get; } = URN.Parse(urn);
    
    public string DisplayName { get; } = displayName;
    public string Description { get; } = description;
    public string Category { get; } = category;
    
    public ISceneSimulation.SystemPhase Phase { get; } = phase;
    
    /// <summary>
    /// True if this system is a core system (Camera, Tile rendering, etc.).
    /// </summary>
    public bool IsCore { get; } = isCore;
    
    /// <summary>
    /// Optional warning to display when the user tries to disable this system.
    /// </summary>
    public string? DisableWarning { get; } = disableWarning;
}