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
using System.Numerics;
using Hexa.NET.ImGui;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;

public class UlidPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<Ulid> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    private IEditorUiBindableView? _modal;
    
    private Ulid _value = Ulid.Empty;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for UlidPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<Ulid> descriptor)
        {
            Logger.Error("Invalid argument type for UlidPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<Ulid> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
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
        string label = _value == Ulid.Empty ? "None (Click to select...)" : _value.ToString();
        ImGui.TextUnformatted(propertyDescriptor.Name);
        if (ImGui.Button($"{label}##SelectRes_{propertyDescriptor.Name}", new Vector2(-1, 0)))
        {
            LocalRouter.ActivateView(
                "rpgc://views/resource_selector",
                new ResourceSelector.ResourceSelectorArguments
                {
                    ResourceTypes = [SDK.Resources.IResourceManager.ResourceType.Image],
                    OnResourceSelected = (resource) =>
                    {
                        if (resource.ResourceId == _value)
                            return;
                        propertyDescriptor.Set(resource.ResourceId);
                        _context.IsDirty = true;
                    }
                }).OnSuccess(selector =>
            {
                _modal = selector;
                ImGui.OpenPopup((_modal as ResourceSelector)?.ModalId);
            });
        }

        if (_value != Ulid.Empty)
        {
            if (ImGui.SmallButton($"Clear##ClearRes_{propertyDescriptor.Name}"))
            {
                propertyDescriptor.Set(Ulid.Empty);
                _context.IsDirty = true;
            }
        }
            
        _modal?.Draw();
    }
}
