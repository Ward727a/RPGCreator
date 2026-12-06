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
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.Registry;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class UiWidgetTextAdvancedEditorController(
    UiWidgetTextAdvancedEditorModel model,
    IDynamicVariableRegistry dynamicVariableRegistry)
{
    public readonly UiWidgetTextAdvancedEditorModel Model = model;

    public void Setup(UiWidgetTextAdvancedEditorArg arg)
    {
        Model.WindowTitle = arg.WindowTitle;
        Model.TextBuffer = arg.InitialText ?? string.Empty;
        Model.OnTextApplied = arg.OnTextApplied;
        Model.SearchQuery = string.Empty;
        Model.ScopeFilterIndex = 0;
    }

    public IEnumerable<IGrouping<string, DynamicVariableDescriptor>> GetVariablesForScope(string scopePrefix)
    {
        return dynamicVariableRegistry.Variables.Values
            .Where(v => v.Key.ToString().StartsWith(scopePrefix, StringComparison.OrdinalIgnoreCase))
            .Where(v => string.IsNullOrWhiteSpace(Model.SearchQuery) ||
                        v.Key.ToString().Contains(Model.SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        v.Description.Contains(Model.SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        v.Category.Contains(Model.SearchQuery, StringComparison.OrdinalIgnoreCase))
            .OrderBy(v => GetCleanSubCategory(v.Category))
            .ThenBy(v => v.Key.ToString())
            .GroupBy(v => GetCleanSubCategory(v.Category));
    }

    private static string GetCleanSubCategory(string rawCategory)
    {
        int slashIdx = rawCategory.IndexOf('/');
        return slashIdx >= 0 && slashIdx + 1 < rawCategory.Length
            ? rawCategory[(slashIdx + 1)..]
            : rawCategory;
    }

    public bool TryGetVariableDescriptor(StringName key, out DynamicVariableDescriptor? descriptor)
        => dynamicVariableRegistry.TryGetDescriptor(key, out descriptor);

    public void InsertVariableTag(StringName key)
    {
        Model.TextBuffer += $"{{{key}}}";
    }

    public void Apply()
    {
        Model.OnTextApplied?.Invoke(Model.TextBuffer);
    }
}