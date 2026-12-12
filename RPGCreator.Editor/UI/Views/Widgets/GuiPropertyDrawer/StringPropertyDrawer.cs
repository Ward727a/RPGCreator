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
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;

public class StringPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<string> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    private string _value = string.Empty;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for StringPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<string> descriptor)
        {
            Logger.Error("Invalid argument type for StringPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<string> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }
        propertyDescriptor = descriptor;
        _context = context;
        _value = propertyDescriptor.Get() ?? string.Empty;
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (_errored)
        {
            ImGui.TextDisabled("[str.err] See log");
            return;
        }
        if (drawAs != EDrawAs.Content)
            return;
        
        
        bool isTextProp = propertyDescriptor.Name.Equals("Text", StringComparison.OrdinalIgnoreCase);

        if (isTextProp)
            ImGui.SetNextItemWidth(ImGui.CalcItemWidth() - 32f);

        if (ImGui.InputText(propertyDescriptor.Name, ref _value, 512))
        {
            propertyDescriptor.Set(_value);
            _context.IsDirty = true;
        }

        if (isTextProp)
        {
            ImGui.SameLine();
            if (ImGui.Button("...##OpenAdvancedTextEditor", new Vector2(26f, 0)))
            {
                GlobalRouter.ActivateView(
                    "rpgc://views/ui_widget_text_advanced_editor",
                    new UiWidgetTextAdvancedEditorArg(_value, newText =>
                    {
                        propertyDescriptor.Set(newText);
                        _context.IsDirty = true;
                    })).OnSuccess(view =>
                {
                    ImModal.Show("Advanced Text Editor", ()=>view.Draw());
                });
            }
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("Open Advanced Dynamic Text Editor");
            }
        }
    }
}