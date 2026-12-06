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
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsCreator;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsCreator;

[EditorUiController]
public class UiWidgetCreatorController(
    UiWidgetCreatorModel model,
    IAssetManager assetManager)
{
    public readonly UiWidgetCreatorModel Model = model;

    public void ApplyKindPreset(UiWidgetKind kind)
    {
        Model.Kind = kind;

        switch (kind)
        {
            case UiWidgetKind.HudOverlay:
                Model.ZOrder = 0;
                Model.PauseGameWhenOpen = false;
                Model.CapturePlayerInput = false;
                Model.ReferenceWidth = 1280;
                Model.ReferenceHeight = 720;
                break;

            case UiWidgetKind.MenuScreen:
                Model.ZOrder = 100;
                Model.PauseGameWhenOpen = true;
                Model.CapturePlayerInput = true;
                Model.ReferenceWidth = 1280;
                Model.ReferenceHeight = 720;
                break;

            case UiWidgetKind.Component:
                Model.ZOrder = 0;
                Model.PauseGameWhenOpen = false;
                Model.CapturePlayerInput = false;
                Model.ReferenceWidth = 256;
                Model.ReferenceHeight = 64;
                break;
        }
    }

    public bool Create()
    {
        if (string.IsNullOrWhiteSpace(Model.Name))
        {
            ImNotify.Show("Validation Error", "UI Widget name cannot be empty.", NotifyType.Error, 4f);
            return false;
        }

        var widget = new UiWidgetDefinition
        {
            Name = Model.Name.Trim(),
            Description = Model.Description,
            Kind = Model.Kind,
            ZOrder = Model.ZOrder,
            PauseGameWhenOpen = Model.PauseGameWhenOpen,
            CapturePlayerInput = Model.CapturePlayerInput,
            ReferenceWidth = Math.Max(16, Model.ReferenceWidth),
            ReferenceHeight = Math.Max(16, Model.ReferenceHeight),
            RootNode = null
        };

        var res = assetManager.SaveAsset(widget);
        if (res.IsFailure)
        {
            ImNotify.Show("Error!", res.Error, NotifyType.Error, 5f);
            return false;
        }

        ImNotify.Show("Success!", $"UI Widget '{widget.Name}' created.", NotifyType.Success, 2f);
        return true;
    }

    public void Clear()
    {
        Model.Name = string.Empty;
        Model.Description = string.Empty;
        ApplyKindPreset(UiWidgetKind.HudOverlay);
    }
}