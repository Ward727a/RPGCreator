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
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsCreator;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Modules.Editor.Ui;
using ImGuiExt = RPGCreator.Editor.ImGuiLib.ImGuiExt;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsCreator;

public class UiWidgetCreator(
    IEditorViewContext context,
    EditorViewDefinition definition,
    UiWidgetCreatorController controller)
    : ComplexEditorUi<UiWidgetCreatorController>(context, definition, controller)
{
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Modal && drawAs != EDrawAs.Content)
            return;

        ImGui.InputText("Name", ref Controller.Model.Name, 256);
        ImGui.SetItemTooltip("Name of the UI Widget (e.g. PlayerHUD, PauseMenu, InventoryScreen).");

        ImGui.InputTextMultiline("Description", ref Controller.Model.Description, 512, new Vector2(0, 60));

        // --- Preset Buttons for Kind ---
        ImGui.SeparatorText("Widget Type");
        DrawKindButton("HUD Overlay", UiWidgetKind.HudOverlay, "Persistent overlay on top of the game (Health Bar, Minimap, Hotbar).");
        ImGui.SameLine();
        DrawKindButton("Menu Screen", UiWidgetKind.MenuScreen, "Interactive screen or modal menu (Title Screen, Pause Menu, Inventory).");
        ImGui.SameLine();
        DrawKindButton("Sub-Component", UiWidgetKind.Component, "Reusable sub-widget meant to be placed inside other HUDs or Menus.");

        // --- Canvas Resolution & Behavior ---
        ImGui.SeparatorText("Canvas & Behavior");

        int[] res = [Controller.Model.ReferenceWidth, Controller.Model.ReferenceHeight];
        if (ImGui.InputInt2("Reference Resolution", ref res[0]))
        {
            Controller.Model.ReferenceWidth = Math.Clamp(res[0], 16, 7680);
            Controller.Model.ReferenceHeight = Math.Clamp(res[1], 16, 4320);
        }
        ImGui.SetItemTooltip("Design canvas size in pixels (e.g. 1280x720 for full screen, or smaller for a sub-component).");

        ImGui.InputInt("Z-Order", ref Controller.Model.ZOrder);
        ImGui.SetItemTooltip("Drawing priority when multiple UI widgets are visible (higher values render on top).");

        ImGui.Checkbox("Pause Game When Open", ref Controller.Model.PauseGameWhenOpen);
        ImGui.Checkbox("Capture Player Input", ref Controller.Model.CapturePlayerInput);

        ImGui.PushFont(null, 14f);
        ImGui.TextDisabled("Controls, layout and events can be designed in the UI Editor after creation.");
        ImGui.PopFont();

        ImGui.Separator();

        if (ImGui.Button("Create", ImGuiExt.ButtonType.Success))
        {
            if (Controller.Create())
            {
                Controller.Clear();
                ImModal.CloseCurrent();
            }
        }

        ImGui.SameLine();
        if (ImGui.Button("Cancel"))
        {
            Controller.Clear();
            ImModal.CloseCurrent();
        }
    }

    private void DrawKindButton(string label, UiWidgetKind kind, string tooltip)
    {
        bool isSelected = Controller.Model.Kind == kind;
        if (isSelected)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.25f, 0.50f, 0.85f, 1.0f));
        }

        if (ImGui.Button(label))
        {
            Controller.ApplyKindPreset(kind);
        }

        if (isSelected)
        {
            ImGui.PopStyleColor();
        }

        ImGui.SetItemTooltip(tooltip);
    }
}
