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

using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.Services.Assets;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.SDK.ECS.Components;

public enum ActorWidgetSpaceMode : byte
{
    /// <summary>
    /// Positioned relative to the Actor in the 2D game world (e.g., Nameplate, Speech Bubble, Interact [E] Prompt).
    /// </summary>
    WorldSpace = 0,

    /// <summary>
    /// Positioned fixed on the screen using its UiWidgetEditor coordinates (e.g., Dialogue Box, Shop Window).
    /// </summary>
    ScreenSpace = 1
}

public class ActorWidgetSlot
{
    public string SlotName { get; set; } = "DefaultUI";

    [AssetReference]
    public Ulid WidgetAssetId { get; set; } = Ulid.Empty;

    public ActorWidgetSpaceMode Space { get; set; } = ActorWidgetSpaceMode.WorldSpace;

    /// <summary>
    /// Local offset & preview box relative to the Actor's (0,0) origin when in WorldSpace mode.
    /// </summary>
    public Rectangle WorldPreviewBounds { get; set; } = new(-16, -24, 64, 20);

    public bool VisibleByDefault { get; set; } = false;
    
    [JsonIgnore]
    public UiWidgetInstance? RuntimeInstance { get; set; }
    
    [JsonIgnore]
    public bool RuntimeIsVisible { get; set; }
}

public struct ActorWidgetComponent
{
    public List<ActorWidgetSlot> Slots;
}
