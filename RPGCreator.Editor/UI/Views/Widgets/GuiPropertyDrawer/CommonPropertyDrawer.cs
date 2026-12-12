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

using Hexa.NET.ImGui;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;

public class BoolPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    
    private bool _errored = false;
    private EditableControlPropertyDescriptor<bool> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    private bool _value;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for BoolPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<bool> descriptor)
        {
            Logger.Error("Invalid argument type for BoolPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<bool> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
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
            ImGui.TextDisabled("[bool.err] See log");
            return;
        }
        if(drawAs != EDrawAs.Content)
            return;
        
        if (ImGui.Checkbox(propertyDescriptor.Name, ref _value))
        {
            propertyDescriptor.Set(_value);
            _context.IsDirty = true;
        }
    }
}

public class FloatPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<float> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private float _value;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for FloatPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<float> descriptor)
        {
            Logger.Error("Invalid argument type for FloatPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<float> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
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
            ImGui.TextDisabled("[flt.err] See log");
            return;
        }
        
        if(drawAs != EDrawAs.Content)
            return;

        if (ImGui.DragFloat(propertyDescriptor.Name, ref _value, 0.5f))
        {
            _value = propertyDescriptor.Coerce(_value);
            if (!propertyDescriptor.Validate(_value))
            {
                return;
            }
            propertyDescriptor.Set(_value);
            _context.IsDirty = true;
        }
    }
}

public class IntPropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<int> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private int _value = 0;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for IntPropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<int> descriptor)
        {
            Logger.Error("Invalid argument type for IntPropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<int> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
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

        if (ImGui.DragInt(propertyDescriptor.Name, ref _value, 1f))
        {
            _value = propertyDescriptor.Coerce(_value);
            if (!propertyDescriptor.Validate(_value))
            {
                return;
            }
            propertyDescriptor.Set(_value);
            _context.IsDirty = true;
        }
    }
}
