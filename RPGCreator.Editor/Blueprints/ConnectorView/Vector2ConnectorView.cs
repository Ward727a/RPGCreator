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
using Hexa.NET.ImNodes;
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.Blueprints.ConnectorView;

[BpConnectorView(typeof(Vector2ConnectorLogic))]
public class Vector2ConnectorView : IConnectorView<Vector2ConnectorLogic>
{
    public Vector4 GetPinColor(Vector2ConnectorLogic connector)
        => new(0.98f, 0.78f, 0.15f, 1.0f);

    public ImNodesPinShape GetPinShape(Vector2ConnectorLogic connector, bool isConnected)
        => isConnected ? ImNodesPinShape.CircleFilled : ImNodesPinShape.Circle;

    public bool DrawInlineInput(Vector2ConnectorLogic connector)
    {
        ImGui.SetNextItemWidth(130f);
        Vector2 val = connector.Value;
        if (ImGui.DragFloat2("##vec2", ref val, 0.5f))
        {
            connector.Value = val;
            return true;
        }
        return false;
    }
}