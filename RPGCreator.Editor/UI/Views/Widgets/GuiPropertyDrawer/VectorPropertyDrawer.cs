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

using System.ComponentModel;
using System.Numerics;
using Hexa.NET.ImGui;
using RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.GuiPropertyDrawer;


public class Vector2PropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<Vector2> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private Vector2 _value;
    private bool _valueChanged;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for Vector2PropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<Vector2> descriptor)
        {
            Logger.Error("Invalid argument type for Vector2PropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<Vector2> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }
        propertyDescriptor = descriptor;
        _context = context;
        _value = propertyDescriptor.Get();
        
        propertyDescriptor.PropertyChanged += OnPropertyDescriptorPropertyChanged;
    }

    private void OnPropertyDescriptorPropertyChanged(object? o, PropertyChangedEventArgs propertyChangedEventArgs)
    {
        _valueChanged = true;
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (_errored)
        {
            ImGui.TextDisabled("[vec2.err] See log");
            return;
        }
        
        if(drawAs != EDrawAs.Content)
            return;

        if (_valueChanged)
        {
            _value = propertyDescriptor.Get();
            _valueChanged = false;
        }

        if (ImGui.DragFloat2(propertyDescriptor.Name, ref _value, 1f))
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

    public override void Dispose()
    {
        propertyDescriptor.PropertyChanged -= OnPropertyDescriptorPropertyChanged;
    }
}

public class Vector3PropertyDrawer(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private bool _errored = false;
    private EditableControlPropertyDescriptor<Vector3> propertyDescriptor;
    private UiWidgetEditor.UiWidgetEditorPropertyContext _context;
    
    private Vector3 _value;
    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetEditor.UiWidgetEditorPropertyContext context)
        {
            Logger.Error("Invalid argument type for Vector3PropertyDrawer. Expected UiWidgetEditor.UiWidgetEditorPropertyContext got {0}", args?.GetType().Name ?? "NULL");
            _errored = true;
            return;
        }

        if (context.PropertyDescriptor is not EditableControlPropertyDescriptor<Vector3> descriptor)
        {
            Logger.Error("Invalid argument type for Vector3PropertyDrawer context descriptor data. Expected EditableControlPropertyDescriptor<Vector3> got {0}", context.PropertyDescriptor?.GetType().Name ?? "NULL");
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
            ImGui.TextDisabled("[vec3.err] See log");
            return;
        }
        
        if(drawAs != EDrawAs.Content)
            return;

        if (ImGui.DragFloat3(propertyDescriptor.Name, ref _value, 1f))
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