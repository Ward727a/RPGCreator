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
using RPGCreator.Editor.UI.Controllers.EditorTools.Payload;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Services.Map;

namespace RPGCreator.Editor.UI.Views.EditorTools.Payload;

public class CollisionPayload(
    IEditorViewContext context,
    EditorViewDefinition definition,
    CollisionPayloadController controller)
    : ComplexEditorUi<CollisionPayloadController>(context, definition, controller)
{
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Content)
            return;

        ImGui.SeparatorText("Map Collision Override Brush");

        var current = Controller.Model.SelectedOverride;

        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1.0f, 0.35f, 0.35f, 1.0f));
        if (ImGui.RadioButton("Force Solid (Block Cell)", current == CollisionOverrideType.ForceSolid))
        {
            Controller.SelectOverride(CollisionOverrideType.ForceSolid);
        }
        ImGui.PopStyleColor();
        ImGui.TextDisabled("  Blocks movement on this map cell\n  (e.g., invisible wall / cliff border).");

        ImGui.Spacing();

        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.35f, 0.95f, 0.45f, 1.0f));
        if (ImGui.RadioButton("Force Passable (Ignore Tiles)", current == CollisionOverrideType.ForcePassable))
        {
            Controller.SelectOverride(CollisionOverrideType.ForcePassable);
        }
        ImGui.PopStyleColor();
        ImGui.TextDisabled("  Allows walking through underlying\n  solid tiles (e.g., bridge / secret path).");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled("Tip: Right-click on the map to reset a\ncell back to its default Tileset collision.");
        ImGui.TextDisabled("Orange = Automatic Tileset Collision.");
    }
}