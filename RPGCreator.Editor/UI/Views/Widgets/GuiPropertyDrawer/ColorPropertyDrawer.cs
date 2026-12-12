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

using System.Numerics;
using Hexa.NET.ImGui;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.Shared.Types;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;

public class ColorPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<Color> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private Vector4 _value;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for ColorPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<Color> descriptor)
        {
            Logger.Error("Invalid argument type for ColorPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<Color> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }
        propertyDescriptor = descriptor;
        _context = context;
        var colValue = propertyDescriptor.Get();
        _value = new Vector4(colValue.R / 255f, colValue.G / 255f, colValue.B / 255f, colValue.A / 255f);
    }
    
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (_errored)
        {
            ImGui.TextDisabled("[color.err] See log");
            return;
        }
        
        if(drawAs != EDrawAs.Content)
            return;

        if (ImGui.ColorEdit4(propertyDescriptor.Name, ref _value))
        {
            var newColor = new Color(
                (byte)(_value.X * 255f),
                (byte)(_value.Y * 255f),
                (byte)(_value.Z * 255f),
                (byte)(_value.W * 255f));
            propertyDescriptor.Set(newColor);
            _context.IsDirty = true;
        }
    }
}