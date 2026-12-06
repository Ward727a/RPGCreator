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

using System.Collections.Generic;
using RPGCreator.Editor.UI.Models.Widgets.AssetsManager;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsManager;

[EditorUiController]
public class UiWidgetMgrController(
    UiWidgetMgrModel model,
    IAssetManager assetManager)
{
    public readonly UiWidgetMgrModel Model = model;
    private ushort _currentWidgetVersion = 0;

    public void LoadWidgets(bool forceRefresh = false)
    {
        var assetVersion = assetManager.GetVersion<UiWidgetDefinition>();
        if (_currentWidgetVersion == assetVersion && !forceRefresh)
            return;

        _currentWidgetVersion = assetVersion;

        List<UiWidgetDefinition> widgets = [];
        foreach (var id in assetManager.ListAssets<UiWidgetDefinition>())
        {
            assetManager.GetAsset<UiWidgetDefinition>(id)
                .OnSuccess(widgets.Add)
                .OnFailure(err => Logger.Error(err));
        }

        Model.Widgets = widgets;

        if (Model.SelectedWidget != null)
        {
            Model.SelectedWidget = widgets.Find(w => w.AssetId == Model.SelectedWidget.AssetId);
        }
    }

    public Result DeleteWidget(UiWidgetDefinition widget)
    {
        var res = assetManager.DeleteAsset(widget.AssetId);
        if (Model.SelectedWidget == widget)
            Model.SelectedWidget = null;
        return res;
    }
}