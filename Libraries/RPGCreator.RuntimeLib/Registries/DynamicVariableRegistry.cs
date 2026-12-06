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
using Microsoft.Extensions.DependencyInjection;
using RPGCreator.Editor.ECS.Flags;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.RuntimeLib.Registries;

[EngineService(typeof(IDynamicVariableRegistry))]
public class DynamicVariableRegistry : IDynamicVariableRegistry
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<StringName, DynamicVariableDescriptor> _variables = new();

    private static readonly QueryDescription ActivePlayerQuery =
        new QueryDescription().WithAll<PlayerControlledFlag>();

    public IReadOnlyDictionary<StringName, DynamicVariableDescriptor> Variables => _variables;

    public DynamicVariableRegistry(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        RegisterBuiltInEntityVariables();
    }

    public void Register(DynamicVariableDescriptor descriptor)
    {
        _variables[descriptor.Key] = descriptor;
    }

    public void Unregister(StringName key)
    {
        _variables.Remove(key);
    }

    public void RegisterEntityComponentVar<TComponent>(
        string suffix,
        string category,
        string description,
        Type valueType,
        string requiredFeatureName,
        ComponentVarGetter<TComponent> getter,
        ComponentVarSetter<TComponent>? setter = null) where TComponent : struct
    {
        RegisterScope("player", $"Player/{category}", ctx => TryGetActivePlayerEntity(ctx.World, out var p) ? p : Entity.Null);
        RegisterScope("self", $"Self (Owner)/{category}", ctx => ctx.SelfEntity);
        RegisterScope("target", $"Target/{category}", ctx => ctx.TargetEntity);

        void RegisterScope(string prefix, string scopedCategory, Func<DynamicVarContext, Entity> entityResolver)
        {
            var fullKey = new StringName($"{prefix}.{suffix}");
            
            Logger.Debug("Registering dynamic variable '{0}' for component '{1}' with suffix '{2}' and category '{3}'", fullKey.ToString(), typeof(TComponent).Name, suffix, scopedCategory);

            Func<DynamicVarContext, BpValue> scopedGetter = ctx =>
            {
                Entity entity = entityResolver(ctx);
                if (entity == Entity.Null || !ctx.World.IsAlive(entity))
                    return default;

                if (!ctx.World.Has<TComponent>(entity))
                {
                    Logger.Once.Warning(
                        "Dynamic variable '{0}' returned default value because the '{1}' entity is missing '{2}' (Feature: {3}).",
                        fullKey.ToString(), prefix, typeof(TComponent).Name, requiredFeatureName);
                    return default;
                }

                ref var comp = ref ctx.World.Get<TComponent>(entity);
                return getter(in comp);
            };

            Action<DynamicVarContext, BpValue>? scopedSetter = null;
            if (setter != null)
            {
                scopedSetter = (ctx, newVal) =>
                {
                    Entity entity = entityResolver(ctx);
                    if (entity == Entity.Null || !ctx.World.IsAlive(entity))
                        return;

                    if (!ctx.World.Has<TComponent>(entity))
                    {
                        Logger.Once.Warning(
                            "Cannot set dynamic variable '{0}' because the '{1}' entity is missing '{2}' (Feature: {3}).",
                            fullKey.ToString(), prefix, typeof(TComponent).Name, requiredFeatureName);
                        return;
                    }

                    ref var comp = ref ctx.World.Get<TComponent>(entity);
                    setter(ref comp, newVal);
                };
            }

            Register(new DynamicVariableDescriptor(
                Key: fullKey,
                Category: scopedCategory,
                Description: description,
                ValueType: valueType,
                RequiredFeatureName: requiredFeatureName,
                Getter: scopedGetter,
                Setter: scopedSetter));
        }
    }

    public bool TryGetDescriptor(StringName key, [NotNullWhen(true)] out DynamicVariableDescriptor? descriptor)
        => _variables.TryGetValue(key, out descriptor);

    public BpValue GetValue(StringName key, Entity selfEntity = default, Entity targetEntity = default)
    {
        var world = ResolveCurrentWorld();
        if (world == null) return default;
        return GetValue(key, new DynamicVarContext(world, selfEntity, targetEntity));
    }

    public BpValue GetValue(StringName key, in DynamicVarContext context)
    {
        if (_variables.TryGetValue(key, out var descriptor))
            return descriptor.Getter(context);

        Logger.Once.Warning("Unknown dynamic variable requested: '{0}'.", key.ToString());
        return default;
    }

    public bool SetValue(StringName key, BpValue value, Entity selfEntity = default, Entity targetEntity = default)
    {
        var world = ResolveCurrentWorld();
        if (world == null) return false;
        return SetValue(key, value, new DynamicVarContext(world, selfEntity, targetEntity));
    }

    public bool SetValue(StringName key, BpValue value, in DynamicVarContext context)
    {
        if (!_variables.TryGetValue(key, out var descriptor) || descriptor.Setter == null)
            return false;

        descriptor.Setter(context, value);
        return true;
    }

    public static bool TryGetActivePlayerEntity(World world, out Entity playerEntity)
    {
        Entity found = Entity.Null;
        world.Query(in ActivePlayerQuery, entity =>
        {
            if (found == Entity.Null)
                found = entity;
        });

        playerEntity = found;
        return found != Entity.Null && world.IsAlive(found);
    }

    private World? ResolveCurrentWorld()
        => _serviceProvider.GetService<ISceneManager>()?.Simulation.CurrentWorld;

    private void RegisterBuiltInEntityVariables()
    {
        // 1. Entity Name (player.name, self.name, target.name) resolved from ActorInstanceComponent -> ActorDefinition
        RegisterEntityComponentVar(
            suffix: "name",
            category: "Identity",
            description: "Display name of the Actor.",
            valueType: typeof(string),
            requiredFeatureName: "Actor",
            getter: (in ActorInstanceComponent inst) =>
            {
                var assetMgr = _serviceProvider.GetService<IAssetManager>();
                if (assetMgr != null && inst.ActorDefinitionId != Ulid.Empty)
                {
                    var res = assetMgr.GetAsset<ActorDefinition>(inst.ActorDefinitionId);
                    if (res.IsSuccess)
                        return BpValue.FromString(res.Value.Name);
                }
                return BpValue.FromString("Unknown");
            });

        // 2. Transform (player.pos.x, self.pos.x, target.pos.x, ...)
        RegisterEntityComponentVar(
            suffix: "pos.x",
            category: "Transform",
            description: "X world position in pixels.",
            valueType: typeof(float),
            requiredFeatureName: "Transform",
            getter: (in t) => BpValue.FromFloat(t.Position.X),
            setter: (ref TransformComponent t, BpValue v) => t.Position.X = v.ToFloat());

        RegisterEntityComponentVar(
            suffix: "pos.y",
            category: "Transform",
            description: "Y world position in pixels.",
            valueType: typeof(float),
            requiredFeatureName: "Transform",
            getter: (in t) => BpValue.FromFloat(t.Position.Y),
            setter: (ref TransformComponent t, BpValue v) => t.Position.Y = v.ToFloat());
    }
    
    private static readonly QueryDescription WorldEntityQuery =
        new QueryDescription().WithAll<WorldEntityFlag>();

    public void RegisterWorldComponentVar<TWorldComponent>(
        StringName key,
        string category,
        string description,
        Type valueType,
        ComponentVarGetter<TWorldComponent> getter,
        ComponentVarSetter<TWorldComponent>? setter = null) where TWorldComponent : struct
    {
        Func<DynamicVarContext, BpValue> worldGetter = ctx =>
        {
            if (!TryGetWorldEntity(ctx.World, out var worldEntity) || !ctx.World.Has<TWorldComponent>(worldEntity))
                return default;

            ref var comp = ref ctx.World.Get<TWorldComponent>(worldEntity);
            return getter(in comp);
        };

        Action<DynamicVarContext, BpValue>? worldSetter = null;
        if (setter != null)
        {
            worldSetter = (ctx, newVal) =>
            {
                if (!TryGetWorldEntity(ctx.World, out var worldEntity) || !ctx.World.Has<TWorldComponent>(worldEntity))
                    return;

                ref var comp = ref ctx.World.Get<TWorldComponent>(worldEntity);
                setter(ref comp, newVal);
            };
        }

        Register(new DynamicVariableDescriptor(
            Key: key,
            Category: category,
            Description: description,
            ValueType: valueType,
            RequiredFeatureName: null,
            Getter: worldGetter,
            Setter: worldSetter));
    }

    public void RegisterGlobalVar(
        StringName key,
        string category,
        string description,
        Type valueType,
        Func<DynamicVarContext, BpValue> getter,
        Action<DynamicVarContext, BpValue>? setter = null)
    {
        Register(new DynamicVariableDescriptor(
            Key: key,
            Category: category,
            Description: description,
            ValueType: valueType,
            RequiredFeatureName: null,
            Getter: getter,
            Setter: setter));
    }

    public static bool TryGetWorldEntity(World world, out Entity worldEntity)
    {
        Entity found = Entity.Null;
        world.Query(in WorldEntityQuery, entity =>
        {
            if (found == Entity.Null)
                found = entity;
        });

        worldEntity = found;
        return found != Entity.Null && world.IsAlive(found);
    }
}