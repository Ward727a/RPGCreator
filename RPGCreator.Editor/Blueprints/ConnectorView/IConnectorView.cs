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
using Hexa.NET.ImNodes;
using RPGCreator.SDK.Blueprints.ConnectorLogics;

namespace RPGCreator.Editor.Blueprints.ConnectorView;

public interface IConnectorView
{
    Vector4 GetPinColor(IConnectorLogic connector);
    ImNodesPinShape GetPinShape(IConnectorLogic connector, bool isConnected);
    bool DrawInlineInput(IConnectorLogic connector);
}

public interface IConnectorView<in TConnector> : IConnectorView
    where TConnector : IConnectorLogic
{
    Vector4 GetPinColor(TConnector connector);
    ImNodesPinShape GetPinShape(TConnector connector, bool isConnected);
    bool DrawInlineInput(TConnector connector);

    Vector4 IConnectorView.GetPinColor(IConnectorLogic connector)
        => connector is TConnector typed ? GetPinColor(typed) : new Vector4(0.8f, 0.8f, 0.8f, 1f);

    ImNodesPinShape IConnectorView.GetPinShape(IConnectorLogic connector, bool isConnected)
        => connector is TConnector typed
            ? GetPinShape(typed, isConnected)
            : (isConnected ? ImNodesPinShape.CircleFilled : ImNodesPinShape.Circle);

    bool IConnectorView.DrawInlineInput(IConnectorLogic connector)
        => connector is TConnector typed && DrawInlineInput(typed);
}