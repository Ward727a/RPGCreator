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

using Microsoft.Extensions.DependencyInjection;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.EngineLib.Registry;

[EngineService(typeof(IBpNodeRegistry))]
public class BpNodeRegistry(IServiceProvider serviceProvider) : IBpNodeRegistry
{
    private readonly Dictionary<URN, INodeLogic> _prototypes = new();
    public IReadOnlyDictionary<URN, INodeLogic> RegisteredNodes => _prototypes;

    public void RegisterNode(Type nodeType, bool overrideIfExist = false)
    {
        if (!typeof(INodeLogic).IsAssignableFrom(nodeType) || nodeType.IsAbstract)
            return;

        if (ActivatorUtilities.CreateInstance(serviceProvider, nodeType) is not INodeLogic instance)
            return;

        if (_prototypes.ContainsKey(instance.Urn) && !overrideIfExist)
        {
            Logger.Warning("Blueprint node {0} is already registered.", instance.Urn);
            return;
        }

        _prototypes[instance.Urn] = instance;
    }

    public void UnregisterNode(URN nodeUrn) => _prototypes.Remove(nodeUrn);

    public INodeLogic? CreateNodeInstance(URN nodeUrn)
    {
        if (!_prototypes.TryGetValue(nodeUrn, out var prototype))
            return null;

        var clone = prototype.Clone();
        clone.RuntimeId = Ulid.NewUlid();
        foreach (var input in clone.Inputs)
        {
            input.RuntimeNodeId = clone.RuntimeId;
            input.RuntimeId = Ulid.NewUlid();
        }
        foreach (var output in clone.Outputs)
        {
            output.RuntimeNodeId = clone.RuntimeId;
            output.RuntimeId = Ulid.NewUlid();
        }
        return clone;
    }
}