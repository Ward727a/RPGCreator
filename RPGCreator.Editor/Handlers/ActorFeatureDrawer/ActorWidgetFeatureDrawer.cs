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
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.RuntimeLib.ECS.Components.Actor;
using RPGCreator.RuntimeLib.GameUI;
using RPGCreator.SDK.ActorFeatures;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.Factories;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.Handlers.ActorFeatureDrawer;

[ActorFeatureDrawer(typeof(ActorWidgetFeatureData))]
public class ActorWidgetFeatureDrawer(
    IAssetManager assetManager,
    IGuiControlFactory controlFactory,
    ISerializerService serializerService,
    IGuiActionRegistry actionRegistry,
    GraphicsDevice graphicsDevice,
    SpriteBatch spriteBatch,
    IFontService fontService,
    ImGuiRenderer imGuiRenderer) : IActorFeatureDrawer<ActorWidgetFeatureData>
{
    private sealed class CachedWidgetPreview
    {
        public RenderTarget2D RenderTarget = null!;
        public ImTextureRef TextureRef;
        public Point ContentBoundsSize;
    }

    public static int SelectedSlotIndex = 0;

    private readonly FnaUiRendererContext _uiRenderer = new(spriteBatch, fontService);
    private readonly Dictionary<Ulid, CachedWidgetPreview> _previewCache = [];

    public bool Draw(ActorWidgetFeatureData feature)
    {
        var changed = false;

        if (ImGui.Button("+ Add UI Widget Slot", new Vector2(-1, 0)))
        {
            feature.Slots.Add(new ActorWidgetSlot
            {
                SlotName = $"UI_{feature.Slots.Count + 1}",
                Space = ActorWidgetSpaceMode.WorldSpace,
                WorldPreviewBounds = new Rectangle(-16, -24, 64, 24),
                VisibleByDefault = true
            });
            SelectedSlotIndex = feature.Slots.Count - 1;
            changed = true;
        }

        if (ImGui.Button("Refresh UI Previews", new Vector2(-1, 0)))
        {
            ClearPreviewCache();
        }

        if (feature.Slots.Count == 0)
        {
            ImGui.TextDisabled("No UI Widgets attached to this Actor.");
            return changed;
        }

        SelectedSlotIndex = Math.Clamp(SelectedSlotIndex, 0, feature.Slots.Count - 1);

        for (var i = 0; i < feature.Slots.Count; i++)
        {
            ImGui.PushID(i);
            var s = feature.Slots[i];
            var isSel = SelectedSlotIndex == i;

            if (ImGui.Selectable($"{s.SlotName} [{s.Space}] {(s.VisibleByDefault ? "(Visible)" : "(Hidden)")}", isSel, ImGuiSelectableFlags.AllowOverlap, new Vector2(ImGui.GetContentRegionAvail().X - 32f, 0)))
            {
                SelectedSlotIndex = i;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton("X"))
            {
                feature.Slots.RemoveAt(i);
                SelectedSlotIndex = Math.Clamp(SelectedSlotIndex, 0, Math.Max(0, feature.Slots.Count - 1));
                ImGui.PopID();
                return true;
            }
            ImGui.PopID();
        }

        ImGui.Separator();

        var slot = feature.Slots[SelectedSlotIndex];
        ImGui.PushID($"SlotEdit_{SelectedSlotIndex}");

        var slotName = slot.SlotName;
        if (ImGui.InputText("Slot Name", ref slotName, 128))
        {
            slot.SlotName = slotName;
            changed = true;
        }

        var currentWidgetName = "None";
        if (slot.WidgetAssetId != Ulid.Empty)
        {
            assetManager.GetAsset<UiWidgetDefinition>(slot.WidgetAssetId).OnSuccess(w => currentWidgetName = w.Name);
        }

        if (ImGui.BeginCombo("UI Widget (.rui)", currentWidgetName))
        {
            if (ImGui.Selectable("None", slot.WidgetAssetId == Ulid.Empty))
            {
                slot.WidgetAssetId = Ulid.Empty;
                changed = true;
            }

            foreach (var id in assetManager.ListAssets<UiWidgetDefinition>())
            {
                var res = assetManager.GetAsset<UiWidgetDefinition>(id);
                if (res.IsFailure) continue;

                if (ImGui.Selectable($"{res.Value.Name}##{id}", slot.WidgetAssetId == id))
                {
                    slot.WidgetAssetId = id;
                    _previewCache.Remove(id);

                    // Auto-size the WorldPreviewBounds to match the Widget's content bounds!
                    var preview = GetOrBuildWidgetPreview(id);
                    if (preview != null)
                    {
                        slot.WorldPreviewBounds = new Rectangle(
                            slot.WorldPreviewBounds.X,
                            slot.WorldPreviewBounds.Y,
                            preview.ContentBoundsSize.X,
                            preview.ContentBoundsSize.Y);
                    }
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        var space = slot.Space;
        if (ImGui.BeginCombo("Placement Space", space.ToString()))
        {
            foreach (var sp in Enum.GetValues<ActorWidgetSpaceMode>())
            {
                if (ImGui.Selectable(sp.ToString(), sp == space))
                {
                    slot.Space = sp;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        var visDefault = slot.VisibleByDefault;
        if (ImGui.Checkbox("Visible By Default", ref visDefault))
        {
            slot.VisibleByDefault = visDefault;
            changed = true;
        }

        if (slot.Space == ActorWidgetSpaceMode.WorldSpace)
        {
            int[] xy = [slot.WorldPreviewBounds.X, slot.WorldPreviewBounds.Y];
            if (ImGui.DragInt2("World Offset (X, Y)", ref xy[0], 0.5f))
            {
                slot.WorldPreviewBounds = new Rectangle(xy[0], xy[1], slot.WorldPreviewBounds.Width, slot.WorldPreviewBounds.Height);
                changed = true;
            }
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled));
            ImGui.TextEllipsis("Tip: Drag the UI directly in the 2D Viewport to position it around the character!");
        }
        else
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled));
            ImGui.TextEllipsis("ScreenSpace uses the screen coordinates configured inside the UI Widget Editor.");
        }

        ImGui.PopStyleColor();

        ImGui.PopID();
        return changed;
    }

    public bool DrawViewport(ActorWidgetFeatureData feature, IActorViewportContext viewport)
    {
        var modified = false;
        var drawList = ImGui.GetWindowDrawList();

        for (var i = 0; i < feature.Slots.Count; i++)
        {
            var slot = feature.Slots[i];
            if (slot.Space != ActorWidgetSpaceMode.WorldSpace)
                continue;

            var isSelectedSlot = SelectedSlotIndex == i;
            var rect = slot.WorldPreviewBounds;

            // 1. Render the actual live UI Widget preview image at exact 1:1 pixel scale with the Actor!
            if (slot.WidgetAssetId != Ulid.Empty)
            {
                var preview = GetOrBuildWidgetPreview(slot.WidgetAssetId);
                if (preview != null)
                {
                    rect.Width = preview.ContentBoundsSize.X;
                    rect.Height = preview.ContentBoundsSize.Y;
                    slot.WorldPreviewBounds = rect;

                    var screenMin = viewport.LocalToScreen(new Vector2(rect.X, rect.Y));
                    var screenMax = viewport.LocalToScreen(new Vector2(rect.Right, rect.Bottom));
                    drawList.AddImage(preview.TextureRef, screenMin, screenMax);
                }
            }

            // 2. Draw interactive selection/drag handle around the UI Widget
            var cyanCol = isSelectedSlot
                ? new Vector4(0.10f, 0.85f, 1.0f, 0.85f)
                : new Vector4(0.10f, 0.70f, 0.90f, 0.45f);

            if (viewport.DrawInteractiveBox(
                    i,
                    ref rect,
                    cyanCol,
                    $"UI: {slot.SlotName}",
                    allowInteraction: isSelectedSlot,
                    allowResize: false))
            {
                slot.WorldPreviewBounds = rect;
                modified = true;
            }
        }

        return modified;
    }

    private CachedWidgetPreview? GetOrBuildWidgetPreview(Ulid widgetId)
    {
        if (_previewCache.TryGetValue(widgetId, out var cached))
            return cached;

        var res = assetManager.GetAsset<UiWidgetDefinition>(widgetId);
        if (res.IsFailure || res.Value.RootNode == null)
            return null;

        var widgetDef = res.Value;
        var controls = new List<BaseControl>();

        foreach (var childDto in widgetDef.RootNode.Children)
        {
            var ctrl = childDto.ToControl(controlFactory, serializerService.JsonOptions, actionRegistry);
            if (ctrl != null)
                controls.Add(ctrl);
        }

        var refW = Math.Clamp(widgetDef.ReferenceWidth, 16, 2048);
        var refH = Math.Clamp(widgetDef.ReferenceHeight, 16, 2048);
        var screenRect = new Rect(0, 0, refW, refH);

        var maxRight = 64f;
        var maxBottom = 24f;

        foreach (var root in controls)
        {
            root.UpdateControl(ImGui.GetIO().DeltaTime, screenRect, screenRect);
            var b = root.Visual.GlobalBounds;
            if (b.Right > maxRight) maxRight = b.Right;
            if (b.Bottom > maxBottom) maxBottom = b.Bottom;
        }

        var targetW = Math.Clamp((int)MathF.Ceiling(maxRight) + 4, 16, refW);
        var targetH = Math.Clamp((int)MathF.Ceiling(maxBottom) + 4, 16, refH);

        var rt = new RenderTarget2D(graphicsDevice, targetW, targetH);
        var prevTargets = graphicsDevice.GetRenderTargets();

        graphicsDevice.SetRenderTarget(rt);
        graphicsDevice.Clear(Microsoft.Xna.Framework.Color.Transparent);

        _uiRenderer.Begin();
        foreach (var root in controls)
        {
            if (root.IsVisible)
                root.DrawControl(_uiRenderer);
        }
        _uiRenderer.Execute();

        graphicsDevice.SetRenderTargets(prevTargets);

        var entry = new CachedWidgetPreview
        {
            RenderTarget = rt,
            TextureRef = imGuiRenderer.BindTexture(rt),
            ContentBoundsSize = new Point(targetW, targetH)
        };

        _previewCache[widgetId] = entry;
        return entry;
    }

    private void ClearPreviewCache()
    {
        foreach (var item in _previewCache.Values)
        {
            imGuiRenderer.UnbindTexture(item.TextureRef);
            item.RenderTarget.Dispose();
        }
        _previewCache.Clear();
    }
}