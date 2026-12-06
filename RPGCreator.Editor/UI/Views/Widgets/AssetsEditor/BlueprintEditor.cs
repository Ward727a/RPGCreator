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
using System.Linq;
using System.Numerics;
using Hexa.NET.ImGui;
using Hexa.NET.ImNodes;
using RPGCreator.Editor.Blueprints.ConnectorView;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;

public class BlueprintEditor(
    IEditorViewContext context,
    EditorViewDefinition definition,
    BlueprintEditorController controller,
    IBpConnectorViewRegistry connectorViews)
    : ComplexEditorUiWindowBase<BlueprintEditorController>(context, definition, controller)
{
    public override void OnActivate(object? args)
    {
        Controller.Setup(args);
    }

    protected override void OnClosed()
    {
        Controller.CompileToCs();
        Controller.Clear();
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Window)
            return;

        ImGui.SetNextWindowSize(new Vector2(1240, 700), ImGuiCond.FirstUseEver);
        if (ImGui.Begin(Name, ref IsOpenInternal, Controller.Model.IsDirty ? ImGuiWindowFlags.UnsavedDocument : ImGuiWindowFlags.None))
        {
            if (Controller.Model.Graph == null)
            {
                ImGui.TextDisabled("No Blueprint graph loaded.");
                ImGui.End();
                return;
            }

            DrawTopToolbar();
            ImGui.Separator();

            if (ImGui.BeginTable("##BpEditor3ColLayout", 3, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable))
            {
                ImGui.TableSetupColumn("My Blueprint", ImGuiTableColumnFlags.WidthFixed, 250f);
                ImGui.TableSetupColumn("Event Graph", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("Details Inspector", ImGuiTableColumnFlags.WidthFixed, 310f);

                // --- LEFT COLUMN: Blueprint Properties & Variables ---
                ImGui.TableNextColumn();
                DrawLeftBlueprintPanel();

                // --- CENTER COLUMN: ImNodes Graph Canvas ---
                ImGui.TableNextColumn();
                DrawCenterGraphCanvas();

                // --- RIGHT COLUMN: Selected Node / Variable Details ---
                ImGui.TableNextColumn();
                DrawRightDetailsPanel();

                ImGui.EndTable();
            }
        }
        ImGui.End();
    }

    private void DrawTopToolbar()
    {
        string saveBtnText = Controller.Model.SharedAsset != null
            ? "Save & Compile (.rbp)"
            : "Save & Compile (Embedded)";

        if (ImGui.Button(saveBtnText, ImGuiExt.ButtonType.Success))
        {
            Controller.SaveAndCompile();
        }

        ImGui.SameLine();

        if (Controller.Model.SharedAsset != null)
        {
            ImGui.TextColored(ImGuiExt.Colors.Success, $"Shared Asset: {Controller.Model.SharedAsset.Name}.rbp");
        }
        else
        {
            ImGui.TextColored(ImGuiExt.Colors.Warning, "Embedded Mode (Stored inside owning UI/Actor — hidden from Asset Explorer)");
            if (Controller.Model.BpReference != null)
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("Promote to Shared Asset (.rbp)"))
                {
                    ImModal.Show("Promote to Shared Blueprint Asset", () =>
                    {
                        ImGui.InputText("Asset Name", ref Controller.Model.PromoteAssetName, 128);
                        if (ImGui.Button("Create & Link", ImGuiExt.ButtonType.Success))
                        {
                            Controller.PromoteToSharedAsset(Controller.Model.PromoteAssetName);
                            ImModal.CloseCurrent();
                        }
                    });
                }
            }
        }
    }

    private void DrawLeftBlueprintPanel()
    {
        var graph = Controller.Model.Graph!;

        ImGui.SeparatorText("Blueprint Overview");
        ImGui.TextDisabled($"Graph ID: {graph.GraphId}");
        ImGui.TextDisabled($"Nodes: {graph.Nodes.Count} | Links: {graph.Links.Count}");

        ImGui.Spacing();
        ImGui.SeparatorText($"Variables ({graph.Parameters.Count})");

        if (ImGui.Button("+ Add Variable", new Vector2(-1, 0)))
        {
            Controller.AddVariable();
        }

        ImGui.TextDisabled("Click the Eye icon to expose a variable\nin the UI / Character Editor.");

        ImGui.BeginChild("##BpVariablesList", Vector2.Zero, ImGuiChildFlags.Borders);

        if (graph.Parameters.Count == 0)
        {
            ImGui.TextDisabled("No variables yet.");
        }
        else
        {
            Ulid? varToDelete = null;
            for (int i = 0; i < graph.Parameters.Count; i++)
            {
                var param = graph.Parameters[i];
                ImGui.PushID(param.Id.ToString());

                // Eye icon button to toggle IsExposed
                string eyeIcon = param.IsExposed ? ImIcon.EyeOn : ImIcon.EyeOff;
                if (param.IsExposed)
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.35f, 0.95f, 0.55f, 1.0f));

                if (ImGui.SmallButton(eyeIcon))
                {
                    param.IsExposed = !param.IsExposed;
                    Controller.Model.IsDirty = true;
                }

                if (param.IsExposed)
                    ImGui.PopStyleColor();

                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip(param.IsExposed
                        ? "Exposed: Editable from Character / UI Editor"
                        : "Internal: Hidden from Character / UI Editor");
                }

                ImGui.SameLine();

                bool isSelected = Controller.Model.InspectorTarget == BpInspectorTargetKind.Variable &&
                                  Controller.Model.SelectedVariableId == param.Id;

                string typeLabel = param.GetTypeDisplayName(Controller.TypesRegistry);
                if (ImGui.Selectable($"{param.Name} ({typeLabel})###var_{param.Id}", isSelected, ImGuiSelectableFlags.AllowOverlap, new Vector2(ImGui.GetContentRegionAvail().X - 26f, 0)))
                {
                    Controller.Model.InspectorTarget = BpInspectorTargetKind.Variable;
                    Controller.Model.SelectedVariableId = param.Id;
                }

                if (!param.BySystem)
                {
                    ImGui.SameLine();
                    if (ImGui.SmallButton("X"))
                        varToDelete = param.Id;
                }

                ImGui.PopID();
            }

            if (varToDelete.HasValue)
            {
                Controller.RemoveVariable(varToDelete.Value);
            }
        }

        ImGui.EndChild();
    }

    private void DrawCenterGraphCanvas()
    {
        ImNodes.BeginNodeEditor();

        if (ImNodes.IsEditorHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
        {
            Controller.Model.NodeSearchQuery = string.Empty;
            ImGui.OpenPopup("##AddRegisteredBpNodePopup");
        }

        DrawAddNodeContextMenu();

        for (int i = 0; i < Controller.Model.Graph!.Nodes.Count; i++)
        {
            var nodeDto = Controller.Model.Graph.Nodes[i];
            if (Controller.Model.LiveNodes.TryGetValue(nodeDto.Id, out var logic))
            {
                DrawNodeLogic(nodeDto, logic);
            }
        }

        foreach (var link in Controller.Model.Graph.Links)
        {
            if (Controller.Model.PinLookup.TryGetValue(link.OutputPinId, out var outPin))
            {
                ImNodes.PushColorStyle(ImNodesCol.Link, connectorViews.GetPinColorU32(outPin.Connector));
                ImNodes.PushColorStyle(ImNodesCol.LinkHovered, connectorViews.GetPinColorU32(outPin.Connector, hovered: true));
                ImNodes.PushColorStyle(ImNodesCol.LinkSelected, connectorViews.GetPinColorU32(outPin.Connector, hovered: true));
                ImNodes.Link(link.LinkId, link.OutputPinId, link.InputPinId);
                ImNodes.PopColorStyle();
                ImNodes.PopColorStyle();
                ImNodes.PopColorStyle();
            }
            else
            {
                ImNodes.Link(link.LinkId, link.OutputPinId, link.InputPinId);
            }
        }

        ImNodes.MiniMap(0.2f, ImNodesMiniMapLocation.BottomRight);
        ImNodes.EndNodeEditor();

        // Detect Node Click / Selection in ImNodes to update the Right Details Panel!
        int hoveredNodeId = 0;
        if (ImNodes.IsNodeHovered(ref hoveredNodeId) && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            Controller.Model.InspectorTarget = BpInspectorTargetKind.Node;
            Controller.Model.SelectedNodeId = hoveredNodeId;
        }

        int startPin = 0, endPin = 0;
        if (ImNodes.IsLinkCreated(ref startPin, ref endPin))
        {
            Controller.TryCreateLink(startPin, endPin);
        }

        int destroyedLinkId = 0;
        if (ImNodes.IsLinkDestroyed(ref destroyedLinkId))
        {
            Controller.RemoveLink(destroyedLinkId);
        }
    }

    private void DrawRightDetailsPanel()
    {
        ImGui.BeginChild("##BpRightDetailsChild", Vector2.Zero);

        if (Controller.Model.InspectorTarget == BpInspectorTargetKind.Node &&
            Controller.Model.Graph != null &&
            Controller.Model.LiveNodes.TryGetValue(Controller.Model.SelectedNodeId, out var nodeLogic))
        {
            var nodeDto = Controller.Model.Graph.Nodes.FirstOrDefault(n => n.Id == Controller.Model.SelectedNodeId);
            ImGui.SeparatorText($"Node: {nodeLogic.Title}");
            ImGui.TextDisabled($"Category: {nodeLogic.Category}");
            ImGui.TextDisabled($"Flow Type: {nodeLogic.FlowType}");
            ImGui.TextDisabled($"URN: {nodeLogic.Urn}");

            if (Controller.Model.SelectedNodeId != 1)
            {
                ImGui.Spacing();
                if (ImGui.Button("Delete Node", ImGuiExt.ButtonType.Error))
                {
                    Controller.DeleteNode(Controller.Model.SelectedNodeId);
                    ImGui.EndChild();
                    return;
                }
            }

            if (nodeDto != null && nodeLogic.Inputs.Count > 0)
            {
                ImGui.Spacing();
                ImGui.SeparatorText("Input Parameters");
                for (int i = 0; i < nodeLogic.Inputs.Count; i++)
                {
                    var input = nodeLogic.Inputs[i];
                    int pinId = BlueprintEditorController.GetPinId(nodeDto.Id, isInput: true, i);
                    bool isConnected = Controller.IsInputPinConnected(pinId);

                    ImGui.PushID(pinId);
                    ImGui.TextUnformatted($"{input.Title} ({input.ValueType.Name})");
                    if (isConnected)
                    {
                        ImGui.TextColored(new Vector4(0.35f, 0.90f, 0.55f, 1f), "  Connected via wire");
                    }
                    else if (input.AllowManualInput)
                    {
                        if (connectorViews.DrawInlineInput(input))
                        {
                            nodeDto.Properties[input.Title] = input.GetRawValue()?.ToString() ?? string.Empty;
                            Controller.Model.IsDirty = true;
                        }
                    }
                    ImGui.Spacing();
                    ImGui.PopID();
                }
            }
        }
        else if (Controller.Model.InspectorTarget == BpInspectorTargetKind.Variable && Controller.Model.Graph != null)
        {
            var param = Controller.Model.Graph.Parameters.FirstOrDefault(p => p.Id == Controller.Model.SelectedVariableId);
            if (param != null)
            {
                ImGui.SeparatorText("Variable Details");

                string varName = param.Name;
                if (ImGui.InputText("Name", ref varName, 128) && !string.IsNullOrWhiteSpace(varName))
                {
                    param.Name = varName.Trim();
                    Controller.Model.IsDirty = true;
                }

                string currType = param.GetTypeDisplayName(Controller.TypesRegistry);
                if (ImGui.BeginCombo("Type", currType))
                {
                    foreach (var (displayName, typeUrn, defaultVal) in BlueprintEditorController.SupportedVariableTypes)
                    {
                        if (ImGui.Selectable(displayName, param.TypeUrn == typeUrn))
                        {
                            param.TypeUrn = typeUrn;
                            param.DefaultValue = defaultVal;
                            Controller.Model.IsDirty = true;
                        }
                    }
                    ImGui.EndCombo();
                }

                bool isExposed = param.IsExposed;
                if (ImGui.Checkbox("Expose in UI / Character Editor", ref isExposed))
                {
                    param.IsExposed = isExposed;
                    Controller.Model.IsDirty = true;
                }

                bool isReadOnly = param.IsReadOnly;
                if (ImGui.Checkbox("Read-Only in Graph", ref isReadOnly))
                {
                    param.IsReadOnly = isReadOnly;
                    Controller.Model.IsDirty = true;
                }

                ImGui.SeparatorText("Default Value");
                DrawParameterDefaultValueInput(param);
            }
        }
        else
        {
            ImGui.SeparatorText("Inspector");
            ImGui.TextDisabled("Click on a Node in the graph or a Variable\non the left to inspect its properties.");
        }

        ImGui.EndChild();
    }

    private void DrawParameterDefaultValueInput(BlueprintParameters param)
    {
        var t = param.GetType(Controller.TypesRegistry);
        if (t == typeof(string))
        {
            string s = param.DefaultValue?.ToString() ?? string.Empty;
            if (ImGui.InputText("Default", ref s, 256))
            {
                param.DefaultValue = s;
                Controller.Model.IsDirty = true;
            }
        }
        else if (t == typeof(int))
        {
            int iv = param.DefaultValue is int i ? i : 0;
            if (ImGui.InputInt("Default", ref iv))
            {
                param.DefaultValue = iv;
                Controller.Model.IsDirty = true;
            }
        }
        else if (t == typeof(float))
        {
            float fv = param.DefaultValue is float f ? f : 0f;
            if (ImGui.DragFloat("Default", ref fv, 0.5f))
            {
                param.DefaultValue = fv;
                Controller.Model.IsDirty = true;
            }
        }
        else if (t == typeof(bool))
        {
            bool bv = param.DefaultValue is bool b && b;
            if (ImGui.Checkbox("Default", ref bv))
            {
                param.DefaultValue = bv;
                Controller.Model.IsDirty = true;
            }
        }
    }

    private void DrawAddNodeContextMenu()
    {
        if (!ImGui.BeginPopup("##AddRegisteredBpNodePopup"))
            return;

        ImGui.SeparatorText("Add Blueprint Node");
        ImGui.SetNextItemWidth(220f);
        ImGui.InputTextWithHint("##NodeSearch", "Search nodes...", ref Controller.Model.NodeSearchQuery, 128);
        ImGui.Separator();

        Vector2 spawnPos = ImGui.GetMousePosOnOpeningCurrentPopup();

        foreach (var categoryGroup in Controller.GetCategorizedNodes(Controller.Model.NodeSearchQuery))
        {
            if (ImGui.BeginMenu(categoryGroup.Key))
            {
                foreach (var nodePrototype in categoryGroup)
                {
                    if (ImGui.MenuItem(nodePrototype.Title))
                    {
                        Controller.AddNode(nodePrototype.Urn, spawnPos);
                        ImGui.CloseCurrentPopup();
                    }
                }
                ImGui.EndMenu();
            }
        }

        ImGui.EndPopup();
    }

    private void DrawNodeLogic(BlueprintNodeDto nodeDto, INodeLogic logic)
    {
        if (Controller.Model.InitializedNodePositions.Add(nodeDto.Id))
        {
            ImNodes.SetNodeEditorSpacePos(nodeDto.Id, nodeDto.EditorPosition);
        }

        ImNodes.BeginNode(nodeDto.Id);

        ImNodes.BeginNodeTitleBar();
        ImGui.TextUnformatted(logic.Title);
        ImNodes.EndNodeTitleBar();

        for (int i = 0; i < logic.Inputs.Count; i++)
        {
            var input = logic.Inputs[i];
            int pinId = BlueprintEditorController.GetPinId(nodeDto.Id, isInput: true, i);
            bool isConnected = Controller.IsInputPinConnected(pinId);

            ImNodes.PushColorStyle(ImNodesCol.Pin, connectorViews.GetPinColorU32(input));
            ImNodes.PushColorStyle(ImNodesCol.PinHovered, connectorViews.GetPinColorU32(input, hovered: true));

            ImNodes.BeginInputAttribute(pinId, connectorViews.GetPinShape(input, isConnected));
            ImGui.TextUnformatted(input.Title);

            if (ImGui.IsItemHovered())
                ImGui.SetTooltip($"Type: {input.ValueType.Name}");

            if (input.AllowManualInput && !isConnected)
            {
                ImGui.SameLine();
                ImGui.PushID(pinId);
                if (connectorViews.DrawInlineInput(input))
                {
                    nodeDto.Properties[input.Title] = input.GetRawValue()?.ToString() ?? string.Empty;
                    Controller.Model.IsDirty = true;
                }
                ImGui.PopID();
            }

            ImNodes.EndInputAttribute();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
        }

        for (int i = 0; i < logic.Outputs.Count; i++)
        {
            var output = logic.Outputs[i];
            int pinId = BlueprintEditorController.GetPinId(nodeDto.Id, isInput: false, i);
            bool isConnected = Controller.Model.Graph != null &&
                               Controller.Model.Graph.Links.Exists(l => l.OutputPinId == pinId);

            ImNodes.PushColorStyle(ImNodesCol.Pin, connectorViews.GetPinColorU32(output));
            ImNodes.PushColorStyle(ImNodesCol.PinHovered, connectorViews.GetPinColorU32(output, hovered: true));

            ImNodes.BeginOutputAttribute(pinId, connectorViews.GetPinShape(output, isConnected));
            ImGui.TextUnformatted(output.Title);

            if (ImGui.IsItemHovered())
                ImGui.SetTooltip($"Type: {output.ValueType.Name}");

            ImNodes.EndOutputAttribute();
            ImNodes.PopColorStyle();
            ImNodes.PopColorStyle();
        }

        ImNodes.EndNode();

        nodeDto.EditorPosition = ImNodes.GetNodeEditorSpacePos(nodeDto.Id);
    }
}
