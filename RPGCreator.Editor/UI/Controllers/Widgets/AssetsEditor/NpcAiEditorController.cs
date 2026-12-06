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
using System.Linq;
using Fluxor;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.FNA;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Resources;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.Map;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class NpcAiEditorController(
    NpcAiEditorModel model,
    ISceneManager sceneManager,
    IAssetManager assetManager,
    IResourceManager resourceManager,
    ISerializerService serializerService,
    GraphicsDevice graphicsDevice,
    ImGuiRenderer imGuiRenderer,
    IDispatcher dispatcher,
    IState<SceneState> sceneState)
{
    public readonly NpcAiEditorModel Model = model;

    public ISceneManager SceneManager => sceneManager;
    public Point MapSize => sceneState.Value.MapSize;

    public void RefreshActorsFromMap()
    {
        Ulid previouslySelectedInstanceId = GetSelectedEntry()?.SpawnData.InstanceId ?? Ulid.Empty;

        Model.MapActors.Clear();

        foreach (var layer in sceneManager.ActiveLayers)
        {
            if (layer is not ActorLayer actorLayer || actorLayer.IsPhantom)
                continue;

            foreach (var spawn in actorLayer.Spawns)
            {
                var defRes = assetManager.GetAsset<ActorDefinition>(spawn.ActorDefinitionId);
                if (defRes.IsFailure)
                    continue;

                var actorDef = defRes.Value;

                // Resolve per-instance override first, or base ActorDefinition feature
                var aiFeature = spawn.FeatureOverrides.OfType<ActorAiMovementFeatureData>().FirstOrDefault()
                                ?? actorDef.Features.OfType<ActorAiMovementFeatureData>().FirstOrDefault();

                Model.MapActors.Add(new MapActorEntry(actorLayer, spawn, actorDef, aiFeature));
            }
        }

        if (previouslySelectedInstanceId != Ulid.Empty)
        {
            Model.SelectedActorEntryIndex = Model.MapActors.FindIndex(a => a.SpawnData.InstanceId == previouslySelectedInstanceId);
        }

        if (Model.SelectedActorEntryIndex < 0 && Model.MapActors.Count > 0)
        {
            Model.SelectedActorEntryIndex = 0;
        }
    }

    public MapActorEntry? GetSelectedEntry()
    {
        if (Model.SelectedActorEntryIndex >= 0 && Model.SelectedActorEntryIndex < Model.MapActors.Count)
            return Model.MapActors[Model.SelectedActorEntryIndex];
        return null;
    }

    /// <summary>
    /// Ensures the selected Actor instance has its own modifiable <see cref="ActorAiMovementFeatureData"/> in <see cref="ActorSpawnData.FeatureOverrides"/>.
    /// </summary>
    public ActorAiMovementFeatureData? EnsureInstanceAiFeature(MapActorEntry entry)
    {
        var existingOverride = entry.SpawnData.FeatureOverrides.OfType<ActorAiMovementFeatureData>().FirstOrDefault();
        if (existingOverride != null)
            return existingOverride;

        ActorAiMovementFeatureData newOverride;
        var baseAi = entry.Definition.Features.OfType<ActorAiMovementFeatureData>().FirstOrDefault();
        if (baseAi != null)
        {
            serializerService.Serialize(baseAi, typeof(ActorAiMovementFeatureData), out var json);
            newOverride = serializerService.Deserialize(json, typeof(ActorAiMovementFeatureData)) as ActorAiMovementFeatureData
                          ?? new ActorAiMovementFeatureData();
        }
        else
        {
            newOverride = new ActorAiMovementFeatureData
            {
                Mode = NpcAiMovementMode.Patrol,
                WanderZoneGrid = new Rectangle(
                    Math.Max(0, entry.SpawnData.GridPosition.X - 2),
                    Math.Max(0, entry.SpawnData.GridPosition.Y - 2),
                    5, 5)
            };
        }

        entry.SpawnData.FeatureOverrides.Add(newOverride);
        ApplyModifiedSpawn(entry);
        RefreshActorsFromMap();
        return newOverride;
    }

    public void ApplyModifiedSpawn(MapActorEntry entry)
    {
        entry.OwningLayer.Add(entry.SpawnData.GridPosition, entry.SpawnData);
        dispatcher.Dispatch(new SceneStateActions.MapModified());
    }

    public ImTextureRef? GetOrBindResourceTexture(Ulid resourceId)
    {
        if (resourceId == Ulid.Empty) return null;
        if (Model.BoundTexturesByResourceId.TryGetValue(resourceId, out var cached))
            return cached;

        resourceManager.GetResource(resourceId)
            .OnSuccess(data =>
            {
                var tex = Texture2D.FromMemory(graphicsDevice, data);
                Model.BoundTexturesByResourceId[resourceId] = imGuiRenderer.BindTexture(tex);
            })
            .OnFailure(err =>
            {
                Logger.Once.Error("NpcAiEditor failed to load texture {0}: {1}", resourceId, err);
                Model.BoundTexturesByResourceId[resourceId] = null;
            });

        return Model.BoundTexturesByResourceId.GetValueOrDefault(resourceId);
    }

    public ImTextureRef? GetOrBindPathTexture(string localPath)
    {
        if (string.IsNullOrWhiteSpace(localPath)) return null;
        if (Model.BoundTexturesByPath.TryGetValue(localPath, out var cached))
            return cached;

        resourceManager.GetResource(localPath)
            .OnSuccess(data =>
            {
                var tex = Texture2D.FromMemory(graphicsDevice, data);
                Model.BoundTexturesByPath[localPath] = imGuiRenderer.BindTexture(tex);
            })
            .OnFailure(err =>
            {
                Logger.Once.Error("NpcAiEditor failed to load path texture {0}: {1}", localPath, err);
                Model.BoundTexturesByPath[localPath] = null;
            });

        return Model.BoundTexturesByPath.GetValueOrDefault(localPath);
    }

    public void CleanupTextures()
    {
        foreach (var tex in Model.BoundTexturesByResourceId.Values)
        {
            if (!tex.HasValue) continue;
            var info = imGuiRenderer.UnbindTexture(tex.Value);
            info?.Texture.Dispose();
        }
        Model.BoundTexturesByResourceId.Clear();

        foreach (var tex in Model.BoundTexturesByPath.Values)
        {
            if (!tex.HasValue) continue;
            var info = imGuiRenderer.UnbindTexture(tex.Value);
            info?.Texture.Dispose();
        }
        Model.BoundTexturesByPath.Clear();
    }
}