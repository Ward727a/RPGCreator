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
using Hexa.NET.ImNodes;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsManager;

public class TestBlueprintMgr(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    public void Test()
    {
        // ImGui.EndChild must always be called, regardless of BeginChild's return value.
        if (ImGui.BeginChild("TestBP"))
        {
            ImNodes.BeginNodeEditor();

            ImNodes.BeginNode(0);

            ImNodes.BeginInputAttribute(1, ImNodesPinShape.Triangle);
            ImGui.TextUnformatted("In");
            ImNodes.EndInputAttribute();

            // Every Begin*Attribute must be closed by its matching End*Attribute,
            // otherwise ImNodes asserts/aborts natively (-> ExecutionEngineException).
            ImNodes.BeginOutputAttribute(2, ImNodesPinShape.Triangle);
            ImGui.TextUnformatted("Out");
            ImNodes.EndOutputAttribute();

            ImNodes.EndNode();

            ImNodes.EndNodeEditor();
        }
        ImGui.EndChild();
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        Test();
    }
}