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

[BpConnectorView(typeof(StringConnectorLogic))]
public class StringConnectorView : IConnectorView<StringConnectorLogic>
{
    public Vector4 GetPinColor(StringConnectorLogic connector)
        => new(0.95f, 0.20f, 0.78f, 1.0f);

    public ImNodesPinShape GetPinShape(StringConnectorLogic connector, bool isConnected)
        => isConnected ? ImNodesPinShape.CircleFilled : ImNodesPinShape.Circle;

    public bool DrawInlineInput(StringConnectorLogic connector)
    {
        ImGui.SetNextItemWidth(130f);
        string val = connector.Value ?? string.Empty;
        if (ImGui.InputText("##str", ref val, 256))
        {
            connector.Value = val;
            return true;
        }
        return false;
    }
}