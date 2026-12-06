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

[BpConnectorView(typeof(BoolConnectorLogic))]
public class BoolConnectorView : IConnectorView<BoolConnectorLogic>
{
    public Vector4 GetPinColor(BoolConnectorLogic connector)
        => new(0.88f, 0.16f, 0.16f, 1.0f);

    public ImNodesPinShape GetPinShape(BoolConnectorLogic connector, bool isConnected)
        => isConnected ? ImNodesPinShape.CircleFilled : ImNodesPinShape.Circle;

    public bool DrawInlineInput(BoolConnectorLogic connector)
    {
        bool val = connector.Value;
        if (ImGui.Checkbox("##bool", ref val))
        {
            connector.Value = val;
            return true;
        }
        return false;
    }
}