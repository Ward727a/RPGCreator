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
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsManager;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsManager;

public class UiWidgetMgr(
    IEditorViewContext context,
    EditorViewDefinition definition,
    UiWidgetMgrController controller)
    : ComplexEditorUi<UiWidgetMgrController>(context, definition, controller)
{
    public override void OnActivate(object? args)
    {
        Controller.LoadWidgets();
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Content)
            return;

        Controller.LoadWidgets();

        if (ImGui.Button("New"))
        {
            LocalRouter.ActivateView("rpgc://views/asset_creator/ui_widget_creator").OnSuccess(view =>
            {
                ImModal.Show(view.Name, () => view.Draw(EDrawAs.Modal), true, () => Controller.LoadWidgets(true));
            }).OnFailure(err => Logger.Error(err));
        }

        ImGui.SameLine();
        ImGui.BeginDisabled(Controller.Model.SelectedWidget == null);

        if (ImGui.Button("Edit"))
        {
            GlobalRouter.ActivateView("rpgc://views/asset_editor/ui_widget_editor", Controller.Model.SelectedWidget)
                .OnSuccess(view =>
                {
                    if (view is IEditorUiWindow window)
                        EditorWindowManager.Open(window, MainEditorUiWindow.WindowGroup);
                })
                .OnFailure(err => Logger.Error(err));
        }

        ImGui.SameLine();
        if (ImGui.Button("Delete", ImGuiExt.ButtonType.Error))
        {
            ImModal.Show("Are you sure?", () =>
            {
                ImGui.Text("Are you sure that you want to delete the selected UI Widget?");
                ImGui.TextDisabled("Selected:");
                ImGui.SameLine(0f);
                ImGui.Text(Controller.Model.SelectedWidget?.Name ?? "[!!ERROR!!]");
                ImGui.Separator();

                if (ImGui.Button("Yes, delete it.", ImGuiExt.ButtonType.Error))
                {
                    Controller.DeleteWidget(Controller.Model.SelectedWidget!);
                    Controller.LoadWidgets(true);
                    ImModal.CloseCurrent();
                }
                ImGui.SetItemTooltip("This action cannot be undone!");

                ImGui.SameLine();
                if (ImGui.Button("No"))
                {
                    ImModal.CloseCurrent();
                }
            });
        }

        ImGui.EndDisabled();

        // Filter by Kind (All / HudOverlay / MenuScreen / Component)
        ImGui.SameLine();
        ImGui.SetNextItemWidth(160f);
        string filterLabel = Controller.Model.KindFilter?.ToString() ?? "All Kinds";
        if (ImGui.BeginCombo("##KindFilter", filterLabel))
        {
            if (ImGui.Selectable("All Kinds", Controller.Model.KindFilter == null))
                Controller.Model.KindFilter = null;

            foreach (var kind in Enum.GetValues<UiWidgetKind>())
            {
                if (ImGui.Selectable(kind.ToString(), Controller.Model.KindFilter == kind))
                    Controller.Model.KindFilter = kind;
            }
            ImGui.EndCombo();
        }

        ImGui.Separator();

        if (Controller.Model.Widgets.Count <= 0)
        {
            ImGui.TextDisabled("No UI Widgets found. Create a new HUD, Menu, or Component to see it appear here.");
            return;
        }

        if (ImGui.BeginTable("##UiWidgetsListTable", 4, ImGuiTableFlags.BordersInner | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable))
        {
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Kind", ImGuiTableColumnFlags.WidthFixed, 110f);
            ImGui.TableSetupColumn("Resolution", ImGuiTableColumnFlags.WidthFixed, 100f);
            ImGui.TableSetupColumn("Z-Order", ImGuiTableColumnFlags.WidthFixed, 70f);
            ImGui.TableHeadersRow();

            for (int i = 0; i < Controller.Model.Widgets.Count; i++)
            {
                var widget = Controller.Model.Widgets[i];
                if (Controller.Model.KindFilter.HasValue && widget.Kind != Controller.Model.KindFilter.Value)
                    continue;

                ImGui.PushID(i);
                ImGui.TableNextRow();

                ImGui.TableNextColumn();
                if (ImGui.Selectable($"{widget.Name}##{widget.AssetId}", Controller.Model.SelectedWidget == widget, ImGuiSelectableFlags.SpanAllColumns))
                {
                    Controller.Model.SelectedWidget = widget;
                }

                ImGui.TableNextColumn();
                ImGui.TextDisabled(widget.Kind.ToString());

                ImGui.TableNextColumn();
                ImGui.TextDisabled($"{widget.ReferenceWidth}x{widget.ReferenceHeight}");

                ImGui.TableNextColumn();
                ImGui.Text(widget.ZOrder.ToString());

                ImGui.PopID();
            }

            ImGui.EndTable();
        }
    }
}
