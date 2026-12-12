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
using System.Linq;
using System.Numerics;
using Hexa.NET.ImGui;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Services.Assets;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;

public class BpRefPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition, IAssetManager assetManager) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<BlueprintReference> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private BlueprintReference? _value;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for BpRefPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<BlueprintReference> descriptor)
        {
            Logger.Error("Invalid argument type for BpRefPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<BlueprintReference> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }
        propertyDescriptor = descriptor;
        _context = context;
        _value = propertyDescriptor.Get();
    }
    
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (_errored)
        {
            ImGui.TextDisabled("[int.err] See log");
            return;
        }
        
        if(drawAs != EDrawAs.Content)
            return;

        if (_value == null)
            return;

        int modeInt = (int)_value.Mode;
        if (ImGui.RadioButton("Embedded (Unique)", ref modeInt, (int)BlueprintStorageMode.Embedded))
        {
            _value.Mode = BlueprintStorageMode.Embedded;
            _value.EmbeddedGraph ??= BlueprintGraphData.CreateWithStartNode();
            _context.IsDirty = true;
        }
        ImGui.SameLine();
        if (ImGui.RadioButton("Shared Asset (.rbp)", ref modeInt, (int)BlueprintStorageMode.SharedAsset))
        {
            _value.Mode = BlueprintStorageMode.SharedAsset;
            _context.IsDirty = true;
        }

        if (_value.Mode == BlueprintStorageMode.Embedded)
        {
            if (ImGui.Button("Open Blueprint Editor", new Vector2(-1, 28)))
            {
                _value.EmbeddedGraph ??= BlueprintGraphData.CreateWithStartNode();
                GlobalRouter.ActivateView("rpgc://views/blueprint_editor", _value).OnSuccess(view =>
                {
                    if (view is IEditorUiWindow win)
                        EditorWindowManager.Open(win, MainEditorUiWindow.WindowGroup);
                });
            }
        }
        else
        {
            // Shared Asset selector + Open button
            var sharedBlueprints = GetAllSharedBlueprints();
            var currentBp = sharedBlueprints.FirstOrDefault(b => b.AssetId == _value.SharedAssetId);
            string preview = currentBp != null ? currentBp.Name : "Select Shared Blueprint...";

            if (ImGui.BeginCombo("##SharedBpCombo", preview))
            {
                foreach (var bp in sharedBlueprints)
                {
                    if (ImGui.Selectable($"{bp.Name}##{bp.AssetId}", bp.AssetId == _value.SharedAssetId))
                    {
                        _value.SharedAssetId = bp.AssetId;
                        _context.IsDirty = true;
                    }
                }
                ImGui.EndCombo();
            }

            if (_value.SharedAssetId != Ulid.Empty && ImGui.Button("Edit Shared Blueprint", new Vector2(-1, 28)))
            {
                GlobalRouter.ActivateView("rpgc://views/blueprint_editor", _value).OnSuccess(view =>
                {
                    if (view is IEditorUiWindow win)
                        EditorWindowManager.Open(win, MainEditorUiWindow.WindowGroup);
                });
            }
        }
    }
    
    // HELPER

    private List<BlueprintAssetDefinition> GetAllSharedBlueprints()
    {
        var list = new List<BlueprintAssetDefinition>();
        foreach (var id in assetManager.ListAssets<BlueprintAssetDefinition>())
            assetManager.GetAsset<BlueprintAssetDefinition>(id).OnSuccess(list.Add);
        return list;
    }
}