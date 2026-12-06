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
using System.Collections.Generic;
using System.Numerics;
using Hexa.NET.ImGui;
using Hexa.NET.ImNodes;
using Microsoft.Extensions.DependencyInjection;
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Enums;

namespace RPGCreator.Editor.Blueprints.ConnectorView;

[EngineService(typeof(IBpConnectorViewRegistry), ServiceLifetime.Singleton, EngineModeFlags.Editor)]
public class BpConnectorViewRegistry(IServiceProvider serviceProvider) : IBpConnectorViewRegistry
{
    private readonly Dictionary<Type, IConnectorView> _views = new();
    private readonly IConnectorView _fallbackView = new DefaultFallbackConnectorView();

    public void RegisterView(Type connectorType, Type viewType)
    {
        if (!typeof(IConnectorView).IsAssignableFrom(viewType) || viewType.IsAbstract)
        {
            Logger.Error("Type '{0}' does not implement IConnectorView.", viewType.Name);
            return;
        }

        if (ActivatorUtilities.CreateInstance(serviceProvider, viewType) is IConnectorView viewInstance)
        {
            _views[connectorType] = viewInstance;
        }
    }

    public void UnregisterView(Type connectorType)
    {
        _views.Remove(connectorType);
    }

    public IConnectorView GetView(IConnectorLogic connector)
    {
        var type = connector.GetType();

        // 1. Exact type match (e.g., StringConnectorLogic)
        if (_views.TryGetValue(type, out var exactView))
            return exactView;

        // 2. Open generic type match (e.g., ObjectConnectorLogic<T> -> ObjectConnectorLogic<>)
        if (type.IsGenericType && _views.TryGetValue(type.GetGenericTypeDefinition(), out var genericView))
            return genericView;

        return _fallbackView;
    }

    public uint GetPinColorU32(IConnectorLogic connector, bool hovered = false)
    {
        var col = GetView(connector).GetPinColor(connector);
        if (hovered)
        {
            col = Vector4.Clamp(col + new Vector4(0.18f, 0.18f, 0.18f, 0f), Vector4.Zero, Vector4.One);
        }
        return ImGui.GetColorU32(col);
    }

    public ImNodesPinShape GetPinShape(IConnectorLogic connector, bool isConnected)
        => GetView(connector).GetPinShape(connector, isConnected);

    public bool DrawInlineInput(IConnectorLogic connector)
        => GetView(connector).DrawInlineInput(connector);

    private sealed class DefaultFallbackConnectorView : IConnectorView
    {
        public Vector4 GetPinColor(IConnectorLogic connector) => new(0.05f, 0.72f, 0.98f, 1.0f);
        public ImNodesPinShape GetPinShape(IConnectorLogic connector, bool isConnected)
            => isConnected ? ImNodesPinShape.CircleFilled : ImNodesPinShape.Circle;
        public bool DrawInlineInput(IConnectorLogic connector) => false;
    }
}