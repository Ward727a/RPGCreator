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
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.Shared.Types;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;

public class UiWidgetTextAdvancedEditor(
    IEditorViewContext viewContext,
    EditorViewDefinition definition,
    UiWidgetTextAdvancedEditorController controller)
    : ComplexEditorUiWindowBase<UiWidgetTextAdvancedEditorController>(viewContext, definition, controller)
{
    public override void OnActivate(object? args)
    {
        if (args is UiWidgetTextAdvancedEditorArg editorArg)
        {
            Controller.Setup(editorArg);
        }
    }

    protected override void OnOpened()
    {
        ImGui.OpenPopup("###ui_widget_text_advanced_editor");
    }


    private readonly float _footerHeight = ImGui.GetFrameHeightWithSpacing() + 8f;
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        DrawTopToolbar();
        ImGui.Separator();

        if (ImGui.BeginTable("##TextAdvancedEditorSplit", 2, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable, new Vector2(0, -_footerHeight)))
        {
            ImGui.TableSetupColumn("Text Content", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Variable Browser", ImGuiTableColumnFlags.WidthFixed, 380f);

            ImGui.TableNextColumn();
            DrawLeftEditorColumn();

            ImGui.TableNextColumn();
            DrawRightVariableBrowserColumn();

            ImGui.EndTable();
        }

        ImGui.Separator();
        DrawBottomFooter();
    }

    private void DrawTopToolbar()
    {
        if (ImGui.Button("Clear Text"))
        {
            Controller.Model.TextBuffer = string.Empty;
        }

        ImGui.SameLine(ImGui.GetWindowWidth() - 265f);
        ImGui.SetNextItemWidth(250f);
        ImGui.InputTextWithHint("##VarSearch", "Search variables...", ref Controller.Model.SearchQuery, 128);
    }

    private void DrawLeftEditorColumn()
    {
        ImGui.SeparatorText("Text Content");
        ImGui.InputTextMultiline("##ModalTextMultiline", ref Controller.Model.TextBuffer, 2048, new Vector2(-1, 220f));

        ImGui.Spacing();
        ImGui.SeparatorText("Detected Dynamic Tags Validation");
        ImGui.BeginChild("##DetectedTagsValidationBox", new Vector2(0, -_footerHeight), ImGuiChildFlags.Borders);
        DrawDetectedTagsValidation(Controller.Model.TextBuffer);
        ImGui.EndChild();
    }

    private void DrawRightVariableBrowserColumn()
    {
        ImGui.SeparatorText("Dynamic Variables Browser");

        if (ImGui.BeginTabBar("##VariableScopesTabBar"))
        {
            if (ImGui.BeginTabItem("Player"))
            {
                DrawScopeVariablesList("player.");
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Self (NPC)"))
            {
                DrawScopeVariablesList("self.");
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("Target"))
            {
                DrawScopeVariablesList("target.");
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("World"))
            {
                DrawScopeVariablesList("world.");
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }
    }

    private void DrawScopeVariablesList(string scopePrefix)
    {
        ImGui.BeginChild($"##VarBrowserScroll_{scopePrefix}", new Vector2(0, -_footerHeight));

        bool anyFound = false;
        foreach (var group in Controller.GetVariablesForScope(scopePrefix))
        {
            anyFound = true;
            if (ImGui.CollapsingHeader(group.Key, ImGuiTreeNodeFlags.DefaultOpen))
            {
                ImGui.Indent(6f);
                foreach (var v in group)
                {
                    ImGui.PushID(v.Key.ToString());

                    if (ImGui.SmallButton("+ Insert"))
                    {
                        Controller.InsertVariableTag(v.Key);
                    }

                    ImGui.SameLine();
                    ImGui.TextColored(new Vector4(0.35f, 0.85f, 1.0f, 1.0f), $"{{{v.Key}}}");
                    ImGui.SameLine();
                    ImGui.TextDisabled($"({v.ValueType.Name})");

                    if (!string.IsNullOrEmpty(v.RequiredFeatureName))
                    {
                        ImGui.SameLine();
                        ImGui.TextColored(new Vector4(0.95f, 0.75f, 0.25f, 1.0f), $"[{v.RequiredFeatureName}]");
                    }

                    if (!string.IsNullOrWhiteSpace(v.Description))
                    {
                        ImGui.TextDisabled($"   {v.Description}");
                    }

                    ImGui.Spacing();
                    ImGui.PopID();
                }
                ImGui.Unindent(6f);
            }
        }

        if (!anyFound)
        {
            ImGui.TextDisabled("No variables matching filter in this scope.");
        }

        ImGui.EndChild();
    }

    private void DrawDetectedTagsValidation(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('{'))
        {
            ImGui.TextDisabled("No {dynamic.variable} tags in this text.");
            return;
        }

        ReadOnlySpan<char> span = text.AsSpan();
        int cursor = 0;
        bool foundAny = false;

        while (cursor < span.Length)
        {
            int open = span[cursor..].IndexOf('{');
            if (open < 0) break;
            open += cursor;

            int close = span[(open + 1)..].IndexOf('}');
            if (close < 0) break;
            close += open + 1;

            ReadOnlySpan<char> keySpan = span[(open + 1)..close].Trim();
            if (!keySpan.IsEmpty)
            {
                foundAny = true;
                var key = new StringName(keySpan);
                if (Controller.TryGetVariableDescriptor(key, out var desc) && desc != null)
                {
                    string req = !string.IsNullOrEmpty(desc.RequiredFeatureName)
                        ? $" — Requires Feature: {desc.RequiredFeatureName}"
                        : string.Empty;
                    ImGui.TextColored(new Vector4(0.35f, 0.95f, 0.50f, 1.0f), $"✓ {{{key}}} ({desc.ValueType.Name}{req})");
                }
                else
                {
                    ImGui.TextColored(new Vector4(1.0f, 0.35f, 0.35f, 1.0f), $"✗ {{{keySpan.ToString()}}} — Unknown variable key!");
                }
            }

            cursor = close + 1;
        }

        if (!foundAny)
        {
            ImGui.TextDisabled("No {dynamic.variable} tags in this text.");
        }
    }

    private void DrawBottomFooter()
    {
        if (ImGui.Button("Apply Text", ImGuiExt.ButtonType.Success))
        {
            Controller.Apply();
            ImModal.CloseCurrent();
        }

        ImGui.SameLine();
        if (ImGui.Button("Cancel", ImGuiExt.ButtonType.Error))
        {
            ImModal.CloseCurrent();
        }
    }
}