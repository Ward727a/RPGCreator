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

using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.SDK.Assets.UI;


public enum UiWidgetKind : byte
{
    /// <summary>
    /// Persistent overlay drawn on top of the game (e.g. Health Bar, Minimap, Hotbar).
    /// Does not pause the game or block player movement inputs.
    /// </summary>
    HudOverlay = 0,

    /// <summary>
    /// Interactive menu or screen (e.g. Title Screen, Pause Menu, Inventory, Shop, Dialogue).
    /// Can capture mouse/keyboard focus and optionally pause the game.
    /// </summary>
    MenuScreen = 1,

    /// <summary>
    /// Reusable UI component meant to be placed inside other HUDs or Menus (e.g. Item Slot, Stat Bar).
    /// </summary>
    Component = 2
}

[TypeDiscriminator("rpgc", "sdk", "definitions", "ui_widget")]
[AssetType("ui_widgets", "rui")]
public class UiWidgetDefinition : IAssetDto
{
    public Ulid AssetId { get; init; } = Ulid.NewUlid();
    public List<Ulid> Dependencies { get; init; } = [];

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public UiWidgetKind Kind { get; set; } = UiWidgetKind.HudOverlay;

    /// <summary>
    /// Rendering priority when multiple widgets are displayed simultaneously (higher values render on top).
    /// </summary>
    public int ZOrder { get; set; } = 0;

    /// <summary>
    /// If true, pauses the ECS game simulation while this widget is open on screen.
    /// </summary>
    public bool PauseGameWhenOpen { get; set; } = false;

    /// <summary>
    /// If true, blocks player character movement/combat inputs while this widget is open.
    /// </summary>
    public bool CapturePlayerInput { get; set; } = false;

    /// <summary>
    /// Reference canvas width in pixels used in the UI Designer (default: 1280).
    /// </summary>
    public int ReferenceWidth { get; set; } = 1280;

    /// <summary>
    /// Reference canvas height in pixels used in the UI Designer (default: 720).
    /// </summary>
    public int ReferenceHeight { get; set; } = 720;

    /// <summary>
    /// Root control hierarchy of this widget.
    /// </summary>
    public UiControlNodeDto? RootNode { get; set; }
}