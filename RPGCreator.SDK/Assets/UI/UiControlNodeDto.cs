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

using System.Text.Json;
using RPGCreator.SDK.Factories;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.Registry;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Assets.UI;

/// <summary>
/// Serializable data transfer object representing a single <see cref="BaseControl"/> node,
/// its edited property values, and its children hierarchy inside a <see cref="UiWidgetDefinition"/>.
/// </summary>
public class UiControlNodeDto
{
    public Ulid NodeId { get; init; } = Ulid.NewUlid();

    /// <summary>
    /// The URN of the BaseControl type (e.g. "rpgc://gameUi_control/button_control").
    /// </summary>
    public URN ControlTypeUrn { get; set; } = URN.Empty;

    public string Name { get; set; } = "Control";

    /// <summary>
    /// Maps a property key ("Path|PropertyName", e.g. "Appearance/Position|Position") to its serialized JSON value.
    /// </summary>
    public Dictionary<string, JsonElement> Properties { get; set; } = [];
    
    /// <summary>
    /// Maps an event key ("EventName", e.g. "OnPointerDown") to its serialized JSON value.
    /// </summary>
    public Dictionary<string, UiEventActionDto> Events { get; set; } = [];

    /// <summary>
    /// Child control nodes inside this control.
    /// </summary>
    public List<UiControlNodeDto> Children { get; set; } = [];

    /// <summary>
    /// Captures the state of a live <see cref="BaseControl"/> hierarchy into a serializable <see cref="UiControlNodeDto"/> tree.
    /// </summary>
    public static UiControlNodeDto FromControl(BaseControl control, JsonSerializerOptions jsonOptions)
    {
        var dto = new UiControlNodeDto
        {
            ControlTypeUrn = control.Urn,
            Name = control.Name
        };

        foreach (var prop in control.GetExposedProperties())
        {
            // Skip ReadOnly descriptors and the 'Parent' reference descriptor (handled by Children hierarchy)
            if (prop is not EditableControlPropertyDescriptor || prop.Name == "Parent")
                continue;

            var val = prop.Get();
            if (val == null)
                continue;

            string key = $"{prop.Path}|{prop.Name}";
            dto.Properties[key] = JsonSerializer.SerializeToElement(val, prop.Type, jsonOptions);
        }
        
        foreach (var evt in control.GetExposedEvents())
        {
            if (evt.Action == null) continue;

            var actionAttr = evt.Action.GetType().GetCustomAttributes(typeof(RPGCreator.SDK.GameUI.Core.GuiActionMetaAttribute), false)
                .FirstOrDefault() as RPGCreator.SDK.GameUI.Core.GuiActionMetaAttribute;
            if (actionAttr == null) continue;

            var actionDto = new UiEventActionDto { ActionUrn = actionAttr.Urn };

            if (evt.Action is RPGCreator.SDK.GameUI.Interfaces.IHasControlProperties hasProps)
            {
                foreach (var prop in hasProps.GetEditableProperties())
                {
                    var val = prop.Get();
                    if (val != null)
                        actionDto.ActionProperties[prop.Name] = JsonSerializer.SerializeToElement(val, prop.Type, jsonOptions);
                }
            }

            dto.Events[$"{evt.Category}|{evt.Name}"] = actionDto;
        }

        foreach (var child in control.Children)
        {
            if (child.IsInternal)
                continue;

            dto.Children.Add(FromControl(child, jsonOptions));
        }

        return dto;
    }

    /// <summary>
    /// Reconstructs a live <see cref="BaseControl"/> tree from this DTO using <see cref="IGuiControlFactory"/>.
    /// </summary>
    public BaseControl? ToControl(IGuiControlFactory controlFactory, JsonSerializerOptions jsonOptions, IGuiActionRegistry? actionRegistry = null)
    {
        var controlResult = controlFactory.CreateControl(ControlTypeUrn);

        if (controlResult.IsFailure)
            return null;

        var control = controlResult.Value;
        
        if (control == null)
            return null;

        control.Name = Name;

        // Apply saved property values back to the control's ExposedProperties
        foreach (var prop in control.GetExposedProperties())
        {
            if (prop is not EditableControlPropertyDescriptor editableProp || prop.Name == "Parent")
                continue;

            string key = $"{prop.Path}|{prop.Name}";
            if (!Properties.TryGetValue(key, out var jsonElement))
                continue;

            var deserializedValue = jsonElement.Deserialize(prop.Type, jsonOptions);
            if (deserializedValue != null)
            {
                editableProp.Set(deserializedValue);
            }
        }
        
        if (actionRegistry != null && Events.Count > 0)
        {
            foreach (var evt in control.GetExposedEvents())
            {
                string key = $"{evt.Category}|{evt.Name}";
                if (!Events.TryGetValue(key, out var actionDto) || actionDto.ActionUrn == URN.Empty)
                    continue;

                var actionRes = actionRegistry.CreateAction(actionDto.ActionUrn);
                if (actionRes.IsFailure) continue;

                var actionInstance = actionRes.Value;
                if (actionInstance is RPGCreator.SDK.GameUI.Interfaces.IHasControlProperties hasProps)
                {
                    foreach (var prop in hasProps.GetEditableProperties())
                    {
                        if (actionDto.ActionProperties.TryGetValue(prop.Name, out var elem))
                        {
                            var val = elem.Deserialize(prop.Type, jsonOptions);
                            if (val != null) prop.Set(val);
                        }
                    }
                }

                evt.Action = actionInstance;
            }
        }

        // Recursively instantiate and attach children
        foreach (var childDto in Children)
        {
            var childControl = childDto.ToControl(controlFactory, jsonOptions);
            if (childControl != null)
            {
                control.AddChild(childControl);
            }
        }

        return control;
    }
}