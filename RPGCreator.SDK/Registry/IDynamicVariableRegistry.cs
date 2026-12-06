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

using System.Diagnostics.CodeAnalysis;
using Arch.Core;
using RPGCreator.SDK.Blueprints;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Registry;

public delegate BpValue ComponentVarGetter<TComponent>(in TComponent component) where TComponent : struct;
public delegate void ComponentVarSetter<TComponent>(ref TComponent component, BpValue newValue) where TComponent : struct;

public readonly record struct DynamicVarContext(
    World World,
    Entity SelfEntity = default,
    Entity TargetEntity = default);

public sealed record DynamicVariableDescriptor(
    StringName Key,
    string Category,
    string Description,
    Type ValueType,
    string? RequiredFeatureName,
    Func<DynamicVarContext, BpValue> Getter,
    Action<DynamicVarContext, BpValue>? Setter = null)
{
    public bool IsWritable => Setter != null;
}

public interface IDynamicVariableRegistry : IService
{
    IReadOnlyDictionary<StringName, DynamicVariableDescriptor> Variables { get; }

    void Register(DynamicVariableDescriptor descriptor);
    void Unregister(StringName key);

    /// <summary>
    /// Registers an entity variable once (e.g., suffix = "movement.walk_speed" or "name"),
    /// and automatically binds "player.{suffix}", "self.{suffix}", and "target.{suffix}" as StringName keys!
    /// </summary>
    void RegisterEntityComponentVar<TComponent>(
        string suffix,
        string category,
        string description,
        Type valueType,
        string requiredFeatureName,
        ComponentVarGetter<TComponent> getter,
        ComponentVarSetter<TComponent>? setter = null) where TComponent : struct;
    
    void RegisterWorldComponentVar<TWorldComponent>(
        StringName key,
        string category,
        string description,
        Type valueType,
        ComponentVarGetter<TWorldComponent> getter,
        ComponentVarSetter<TWorldComponent>? setter = null) where TWorldComponent : struct;

    void RegisterGlobalVar(
        StringName key,
        string category,
        string description,
        Type valueType,
        Func<DynamicVarContext, BpValue> getter,
        Action<DynamicVarContext, BpValue>? setter = null);

    bool TryGetDescriptor(StringName key, [NotNullWhen(true)] out DynamicVariableDescriptor? descriptor);

    BpValue GetValue(StringName key, Entity selfEntity = default, Entity targetEntity = default);
    BpValue GetValue(StringName key, in DynamicVarContext context);

    bool SetValue(StringName key, BpValue value, Entity selfEntity = default, Entity targetEntity = default);
    bool SetValue(StringName key, BpValue value, in DynamicVarContext context);
}

