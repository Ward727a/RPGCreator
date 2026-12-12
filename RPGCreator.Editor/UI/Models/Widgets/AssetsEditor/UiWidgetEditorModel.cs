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
using System.Numerics;
using System.Runtime.CompilerServices;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;


[EditorUiModel]
public class UiWidgetEditorModel
{
    public UiWidgetDefinition Widget { get; set; } = null!;
    public StrongBox<bool> SharedIsDirty = new(false);

    public bool IsDirty
    {
        get => SharedIsDirty.Value;
        set => SharedIsDirty.Value = value;
    }

    public string Name = string.Empty;
    public string Description = string.Empty;
    public UiWidgetKind Kind = UiWidgetKind.HudOverlay;
    public int ZOrder = 0;
    public bool PauseGameWhenOpen = false;
    public bool CapturePlayerInput = false;
    public int ReferenceWidth = 1280;
    public int ReferenceHeight = 720;

    // RenderTarget2D at exact ReferenceWidth x ReferenceHeight (e.g. 1280x720)
    public RenderTarget2D? CanvasRenderTarget = null;
    public ImTextureRef? CanvasTextureRef = null;

    // Grid & Snapping settings
    public bool ShowGrid = true;
    public bool SnapToGrid = true;
    public int GridSize = 16;

    // Recent Controls (up to 5 most recently used control types) & Search filter
    public List<Type> RecentControlTypes = [];
    public string ControlBrowserSearchQuery = string.Empty;

    // Live root BaseControl instances
    public List<BaseControl> RootControls = [];
    public BaseControl? SelectedControl = null;

    // Interactive Canvas Drag / Resize state (in 1280x720 reference space)
    public bool IsDraggingControl = false;
    public bool IsResizingControl = false;
    public Vector2 DragStartMouseCanvasPos = Vector2.Zero;
    public Vector2 DragStartControlPosOrSize = Vector2.Zero;
}