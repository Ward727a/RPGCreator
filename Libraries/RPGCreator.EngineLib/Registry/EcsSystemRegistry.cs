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

using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.EngineLib.Registry;

[EngineService(typeof(IEcsSystemRegistry))]
public class EcsSystemRegistry(IEngineConfig engineConfig) : IEcsSystemRegistry
{
    private readonly Dictionary<URN, (Type systemType, EcsSystemAttribute attribute)> _registeredEcsSystems = new();
    private HashSet<URN> _disabledSystems = [];

    public void LoadFromProjectConfig()
    {
        _disabledSystems = engineConfig.Local?.EcsSystems.DisabledSystems ?? [];
    }
    
    public void SaveInProjectConfig()
    {
        engineConfig.Local?.EcsSystems.DisabledSystems = _disabledSystems;
    }
    
    public void RegisterEcsSystem(Type systemType, EcsSystemAttribute attribute)
    {
        _registeredEcsSystems.Add(attribute.Urn, (systemType, attribute));
    }

    public void UnregisterEcsSystem(EcsSystemAttribute attribute)
    {
        _registeredEcsSystems.Remove(attribute.Urn);
    }

    public void SetSystemEnabled(URN systemUrn, bool isEnabled)
    {
        if (isEnabled)
            _disabledSystems.Remove(systemUrn);
        else
            _disabledSystems.Add(systemUrn);
    }
    
    public bool IsSystemEnabled(URN systemUrn) => !_disabledSystems.Contains(systemUrn);
    
    public Result<(Type systemType, EcsSystemAttribute attribute)> GetSystem(URN systemUrn)
    {
        if (_registeredEcsSystems.TryGetValue(systemUrn, out var system))
            return system;
        return Result<(Type systemType, EcsSystemAttribute attribute)>.Failure("System not found");
    }

    public IReadOnlyList<(Type systemType, EcsSystemAttribute attribute)> GetRegisteredEcsSystems()
    {
        return [.. _registeredEcsSystems.Values];
    }

    public IReadOnlyList<URN> GetEnabledSystems()
    {
        return [.. _registeredEcsSystems.Keys.Where(x => !_disabledSystems.Contains(x))];
    }
}