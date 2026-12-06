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
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Views;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.FNA;
using RPGCreator.SDK.ActorFeatures;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Assets.Factions;
using RPGCreator.SDK.Assets.SpriteAnimation;
using RPGCreator.SDK.Assets.Stats;
using RPGCreator.SDK.AssetsPre;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Resources;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;
using Color = RPGCreator.Shared.Types.Color;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class CharacterEditorController(
    CharacterEditorModel model,
    IAssetManager assetManager,
    IActorFeaturesRegistry featuresRegistry,
    ITypesRegistry typesRegistry,
    ISerializerService serializerService,
    IResourceManager resourceManager,
    GraphicsDevice graphicsDevice,
    ImGuiRenderer imGuiRenderer,
    IActorFeatureDrawerRegistry drawerRegistry)
{
    public readonly CharacterEditorModel Model = model;
    private IEditorUiBindableView? _resourceSelectorView = null;

    private ResourceSelector.ResourceSelectorArguments ResourceSelectorArguments => new()
    {
        AllowImportFromOs = true,
        ResourceTypes = [IResourceManager.ResourceType.Image],
        OnResourceSelected = (resource) =>
        {
            if (resource.ResourceId == Model.PortraitResourceId)
            {
                _resourceSelectorView = null;
                return;
            }

            LoadPortraitTexture(resource.ResourceId);
            Model.IsDirty = true;
            _resourceSelectorView = null;
        }
    };

    public void Setup(ActorDefinition actor)
    {
        Clear();

        Model.Actor = actor;
        Model.Name = actor.Name;
        Model.Description = actor.Description;
        Model.PortraitResourceId = actor.IconResource;
        Model.Animations = [];
        foreach (var (slotUrn, animSet) in actor.Animations)
        {
            var clonedSet = new DirectionalAnimationSet();
            foreach (var (dir, clipId) in animSet.Clips)
                clonedSet.Clips[dir] = clipId;
            Model.Animations[slotUrn] = clonedSet;
        }

        Model.Features = [];
        foreach (var feature in actor.Features)
        {
            serializerService.Serialize(feature, feature.GetType(), out var json);
            if (serializerService.Deserialize(json, feature.GetType()) is IActorFeatureData clonedFeature)
            {
                Model.Features.Add(clonedFeature);
            }
        }

        if (Model.PortraitResourceId != Ulid.Empty)
        {
            LoadPortraitTexture(Model.PortraitResourceId);
        }
        
        Model.SpriteOffset = actor.SpriteOffset;
        if (Model.Animations.Count > 0 && !Model.Animations.ContainsKey(Model.PreviewAnimSlot))
            Model.PreviewAnimSlot = Model.Animations.Keys.First();


        Model.IsDirty = false;
    }

    private void LoadPortraitTexture(Ulid resourceId)
    {
        UnbindPortraitTexture();
        Model.PortraitResourceId = resourceId;

        resourceManager.GetResource(resourceId).OnSuccess(data =>
        {
            var texture2D = Texture2D.FromMemory(graphicsDevice, data);
            Model.PortraitTexture = imGuiRenderer.BindTexture(texture2D);
        }).OnFailure(err =>
        {
            Logger.Error("Failed to load character portrait {0}: {1}", resourceId, err);
        });
    }

    public void OpenPortraitSelector(IEditorUiRouterLocal router)
    {
        router.ActivateView("rpgc://views/resource_selector", ResourceSelectorArguments).OnSuccess(selector =>
        {
            _resourceSelectorView = selector;
            ImGui.OpenPopup((_resourceSelectorView as ResourceSelector)?.ModalId);
        });
    }

    public void TryDrawResourceSelector()
    {
        _resourceSelectorView?.Draw(EDrawAs.Modal);
    }

    public IEnumerable<(URN Urn, Type FeatureType, ActorFeatureAttribute Attribute)> GetAvailableFeaturesToAdd()
    {
        var existingTypes = Model.Features.Select(f => f.GetType()).ToHashSet();

        foreach (var (featureType, attr) in featuresRegistry.Features)
        {
            if (existingTypes.Contains(featureType))
                continue;

            var urnRes = typesRegistry.GetKey(featureType);
            if (urnRes.IsSuccess)
                yield return (urnRes.Value, featureType, attr);
        }
    }

    public ActorFeatureAttribute? GetFeatureMetadata(IActorFeatureData feature)
    {
        var urnRes = typesRegistry.GetKey(feature.GetType());
        if (urnRes.IsFailure)
            return null;

        return featuresRegistry.GetFeature(urnRes.Value)?.attribute;
    }

    public void AddFeature(URN featureUrn)
    {
        var instance = featuresRegistry.CreateFeatureInstance(featureUrn);
        if (instance == null)
            return;

        if (instance is RPGCreator.RuntimeLib.ActorFeaturesData.ActorStatsFeatureData statsFeature)
        {
            SyncAllProjectStatsInto(statsFeature);
        }

        Model.Features.Add(instance);
        Model.IsDirty = true;
    }

    public void RemoveFeatureAt(int index)
    {
        if (index < 0 || index >= Model.Features.Count)
            return;

        Model.Features.RemoveAt(index);
        Model.IsDirty = true;
    }

    public void SyncAllProjectStatsInto(RPGCreator.RuntimeLib.ActorFeaturesData.ActorStatsFeatureData statsFeature)
    {
        foreach (var statId in assetManager.ListAssets<StatDefinition>())
        {
            if (statsFeature.BaseStats.ContainsKey(statId))
                continue;

            assetManager.GetAsset<StatDefinition>(statId).OnSuccess(statDef =>
            {
                statsFeature.BaseStats[statId] = statDef.DefaultValue;
            });
        }
    }
    
    public bool DrawFeature(IActorFeatureData feature)
    {
        return drawerRegistry.DrawFeature(feature);
    }
    
    public bool DrawFeatureViewport(IActorFeatureData feature, IActorViewportContext viewport)
        => drawerRegistry.DrawFeatureViewport(feature, viewport);
    
    public IReadOnlyList<SpriteAnimationDefinition> GetAllSpriteAnimations()
    {
        var list = new List<SpriteAnimationDefinition>();
        foreach (var id in assetManager.ListAssets<SpriteAnimationDefinition>())
        {
            assetManager.GetAsset<SpriteAnimationDefinition>(id).OnSuccess(list.Add);
        }
        return list;
    }

    public void AddAnimationSlot(URN slotUrn)
    {
        if (Model.Animations.ContainsKey(slotUrn))
            return;

        Model.Animations[slotUrn] = new DirectionalAnimationSet();
        Model.IsDirty = true;
    }

    public void RemoveAnimationSlot(URN slotUrn)
    {
        if (Model.Animations.Remove(slotUrn))
            Model.IsDirty = true;
    }

    public void Save()
    {
        Model.Actor.Name = Model.Name;
        Model.Actor.Description = Model.Description;
        Model.Actor.IconResource = Model.PortraitResourceId;
        Model.Actor.Animations = new Dictionary<URN, DirectionalAnimationSet>(Model.Animations);
        Model.Actor.Features = [.. Model.Features];
        Model.Actor.SpriteOffset = Model.SpriteOffset;

        var res = assetManager.SaveAsset(Model.Actor);
        if (res.IsFailure)
        {
            ImNotify.Show("Error!", res.Error, NotifyType.Error, 5f);
            return;
        }

        Model.IsDirty = false;
        ImNotify.Show("Saved!", $"Character '{Model.Actor.Name}' saved.", NotifyType.Success, 2f);
    }

    public void Clear()
    {
        UnbindPortraitTexture();
        Model.Animations.Clear();
        Model.Features.Clear();
        
        foreach (var (texRef, _) in Model.BoundSpriteSheets.Values)
        {
            var info = imGuiRenderer.UnbindTexture(texRef);
            if (info is { IsManaged: false }) info.Texture.Dispose();
        }
        Model.BoundSpriteSheets.Clear();
        
        Model.IsDirty = false;
    }

    private void UnbindPortraitTexture()
    {
        if (!Model.PortraitTexture.HasValue)
            return;

        var textureInfo = imGuiRenderer.UnbindTexture(Model.PortraitTexture.Value);
        if (textureInfo is { IsManaged: false })
        {
            textureInfo.Texture.Dispose();
        }
        Model.PortraitTexture = null;
    }
    
    public bool TryGetPreviewAnimationFrame(
        double deltaSeconds,
        out ImTextureRef sheetTexture,
        out System.Numerics.Vector2 uv0,
        out System.Numerics.Vector2 uv1,
        out Point frameSize,
        out bool flipHorizontally,
        out int currentFrameIndex,
        out int totalFrames)
    {
        sheetTexture = default;
        uv0 = System.Numerics.Vector2.Zero;
        uv1 = System.Numerics.Vector2.One;
        frameSize = new Point(32, 32);
        flipHorizontally = false;
        currentFrameIndex = 0;
        totalFrames = 0;

        if (!Model.Animations.TryGetValue(Model.PreviewAnimSlot, out var animSet))
            return false;

        var (animId, flipH) = animSet.Resolve(Model.PreviewDirection);
        if (animId == Ulid.Empty)
            return false;

        var animRes = assetManager.GetAsset<SpriteAnimationDefinition>(animId);
        if (animRes.IsFailure || animRes.Value.SpriteSheetResource == Ulid.Empty || animRes.Value.Frames.Count == 0)
            return false;

        var animDef = animRes.Value;
        var sheetResId = animDef.SpriteSheetResource;

        if (!Model.BoundSpriteSheets.TryGetValue(sheetResId, out var sheetInfo))
        {
            var loaded = false;
            resourceManager.GetResource(sheetResId).OnSuccess(data =>
            {
                var tex2D = Texture2D.FromMemory(graphicsDevice, data);
                sheetInfo = (imGuiRenderer.BindTexture(tex2D), new Point(tex2D.Width, tex2D.Height));
                Model.BoundSpriteSheets[sheetResId] = sheetInfo;
                loaded = true;
            });
            if (!loaded) return false;
        }

        totalFrames = animDef.Frames.Count;
        if (Model.IsAnimPlaying && animDef.Fps > 0f && totalFrames > 1)
        {
            Model.AnimPlaybackTimer += deltaSeconds;
            var ticks = (int)(Model.AnimPlaybackTimer * animDef.Fps);
            currentFrameIndex = ticks % totalFrames;
            Model.ManualFrameIndex = currentFrameIndex;
        }
        else
        {
            currentFrameIndex = Math.Clamp(Model.ManualFrameIndex, 0, totalFrames - 1);
        }

        int tileIdx = animDef.Frames[currentFrameIndex].TileIndex;
        var fw = Math.Max(1, animDef.FrameWidth);
        var fh = Math.Max(1, animDef.FrameHeight);
        var cols = Math.Max(1, sheetInfo.SheetSize.X / fw);

        var srcX = (tileIdx % cols) * fw;
        var srcY = (tileIdx / cols) * fh;

        var u0 = (float)srcX / sheetInfo.SheetSize.X;
        var v0 = (float)srcY / sheetInfo.SheetSize.Y;
        var u1 = (float)(srcX + fw) / sheetInfo.SheetSize.X;
        var v1 = (float)(srcY + fh) / sheetInfo.SheetSize.Y;

        sheetTexture = sheetInfo.TexRef;
        uv0 = flipH ? new System.Numerics.Vector2(u1, v0) : new System.Numerics.Vector2(u0, v0);
        uv1 = flipH ? new System.Numerics.Vector2(u0, v1) : new System.Numerics.Vector2(u1, v1);
        frameSize = new Point(fw, fh);
        flipHorizontally = flipH;
        return true;
    }

}