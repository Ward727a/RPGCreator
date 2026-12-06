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
using System.Linq;
using System.Text.Json;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Views;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.SDK.ActorFeatures;
using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.AssetsPre;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.GameUI.Events.Contexts;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;
using Vector2 = System.Numerics.Vector2;

namespace RPGCreator.Editor.Handlers.ActorFeatureDrawer;

[ActorFeatureDrawer(typeof(ActorTriggerFeatureData))]
public class ActorTriggerFeatureDrawer(
    IGuiActionRegistry actionRegistry,
    ISerializerService serializerService,
    IAssetManager assetManager,
    IEditorUiRouter globalRouter,
    ITypesRegistry typesRegistry) : IActorFeatureDrawer<ActorTriggerFeatureData>
{
    public static int SelectedZoneIndex = 0;

    public bool Draw(ActorTriggerFeatureData feature)
    {
        bool changed = false;

        if (ImGui.Button("+ Add Trigger Zone", new Vector2(-1, 0)))
        {
            feature.Zones.Add(new ActorTriggerZone
            {
                Name = $"Zone #{feature.Zones.Count + 1}",
                LocalBounds = new Rectangle(-12, -12, 56, 56),
                EventType = ActorTriggerEventType.OnInteract
            });
            SelectedZoneIndex = feature.Zones.Count - 1;
            changed = true;
        }

        ImGui.Spacing();

        if (feature.Zones.Count == 0)
        {
            ImGui.TextDisabled("No trigger zones configured.");
            return changed;
        }

        SelectedZoneIndex = Math.Clamp(SelectedZoneIndex, 0, feature.Zones.Count - 1);

        // Zone Selector Tabs / List
        for (int i = 0; i < feature.Zones.Count; i++)
        {
            ImGui.PushID(i);
            var z = feature.Zones[i];
            bool isSel = SelectedZoneIndex == i;

            if (ImGui.Selectable($"{z.Name} [{z.EventType}] ({z.LocalBounds.Width}x{z.LocalBounds.Height})", isSel, ImGuiSelectableFlags.AllowOverlap, new Vector2(ImGui.GetContentRegionAvail().X - 32f, 0)))
            {
                SelectedZoneIndex = i;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton("X"))
            {
                feature.Zones.RemoveAt(i);
                SelectedZoneIndex = Math.Clamp(SelectedZoneIndex, 0, Math.Max(0, feature.Zones.Count - 1));
                changed = true;
                ImGui.PopID();
                return true;
            }

            ImGui.PopID();
        }

        ImGui.Separator();

        // Selected Zone Details
        var zone = feature.Zones[SelectedZoneIndex];
        ImGui.PushID($"ZoneEdit_{SelectedZoneIndex}");

        string name = zone.Name;
        if (ImGui.InputText("Zone Name", ref name, 128))
        {
            zone.Name = name;
            changed = true;
        }

        int[] rect = [zone.LocalBounds.X, zone.LocalBounds.Y, zone.LocalBounds.Width, zone.LocalBounds.Height];
        if (ImGui.DragInt4("Bounds (X, Y, W, H)", ref rect[0], 0.5f))
        {
            zone.LocalBounds = new Rectangle(rect[0], rect[1], Math.Max(1, rect[2]), Math.Max(1, rect[3]));
            changed = true;
        }

        var evtType = zone.EventType;
        if (ImGui.BeginCombo("Trigger Event", evtType.ToString()))
        {
            foreach (var et in Enum.GetValues<ActorTriggerEventType>())
            {
                if (ImGui.Selectable(et.ToString(), et == evtType))
                {
                    zone.EventType = et;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        var filter = zone.Filter;
        if (ImGui.BeginCombo("Actor Filter", filter.ToString()))
        {
            foreach (var flt in Enum.GetValues<ActorTriggerFilterType>())
            {
                if (ImGui.Selectable(flt.ToString(), flt == filter))
                {
                    zone.Filter = flt;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        bool faceTarget = zone.FaceTargetOnTrigger;
        if (ImGui.Checkbox("Face Actor on Trigger", ref faceTarget))
        {
            zone.FaceTargetOnTrigger = faceTarget;
            changed = true;
        }

        ImGui.SeparatorText("Triggered Action");

        // Ensure cached action instance for editing
        if (zone.CachedActionInstance == null && zone.ActionUrn != URN.Empty)
        {
            actionRegistry.CreateAction(zone.ActionUrn).OnSuccess(inst =>
            {
                if (inst is IHasControlProperties hasProps)
                {
                    foreach (var p in hasProps.GetEditableProperties())
                    {
                        if (zone.ActionProperties.TryGetValue(p.Name, out var je))
                        {
                            var v = je.Deserialize(p.Type, serializerService.JsonOptions);
                            if (v != null) p.Set(v);
                        }
                    }
                }
                zone.CachedActionInstance = inst;
            });
        }

        string currentActionLabel = zone.CachedActionInstance?.Name ?? "None";
        if (ImGui.BeginCombo("Action", currentActionLabel))
        {
            if (ImGui.Selectable("None", zone.ActionUrn == URN.Empty))
            {
                zone.ActionUrn = URN.Empty;
                zone.CachedActionInstance = null;
                zone.ActionProperties.Clear();
                changed = true;
            }

            foreach (var meta in actionRegistry.Actions)
            {
                bool compatible = meta.SupportedContexts.Any(c => c.IsAssignableFrom(typeof(EntityTriggerEventContext)));
                if (!compatible) continue;

                if (ImGui.Selectable($"{meta.DisplayName}##{meta.Urn}", zone.ActionUrn == meta.Urn))
                {
                    zone.ActionUrn = meta.Urn;
                    zone.ActionProperties.Clear();
                    actionRegistry.CreateAction(meta.Urn).OnSuccess(inst => zone.CachedActionInstance = inst);
                    changed = true;
                }
            }

            ImGui.EndCombo();
        }

        // Draw editable properties of the selected Action (e.g., BlueprintReference, Widget selector, etc.)
        if (zone.CachedActionInstance is IHasControlProperties actionWithProps)
        {
            ImGui.Indent();
            foreach (var prop in actionWithProps.GetEditableProperties())
            {
                if (DrawActionProperty(prop))
                {
                    var val = prop.Get();
                    zone.ActionProperties[prop.Name] = JsonSerializer.SerializeToElement(val, prop.Type, serializerService.JsonOptions);
                    changed = true;
                }
            }
            ImGui.Unindent();
        }

        ImGui.PopID();
        return changed;
    }

    private bool DrawActionProperty(EditableControlPropertyDescriptor prop)
    {
        bool modified = false;
        var val = prop.Get();

        if (prop.Type == typeof(string))
        {
            string s = (val as string) ?? string.Empty;
            if (ImGui.InputText(prop.Name, ref s, 512))
            {
                prop.Set(s);
                modified = true;
            }
        }
        else if (prop.Type == typeof(int) && val is int iv)
        {
            if (ImGui.DragInt(prop.Name, ref iv))
            {
                prop.Set(iv);
                modified = true;
            }
        }
        else if (prop.Type == typeof(float) && val is float fv)
        {
            if (ImGui.DragFloat(prop.Name, ref fv, 0.5f))
            {
                prop.Set(fv);
                modified = true;
            }
        }
        else if (prop.Type == typeof(bool) && val is bool bv)
        {
            if (ImGui.Checkbox(prop.Name, ref bv))
            {
                prop.Set(bv);
                modified = true;
            }
        }
        else if (prop.Type == typeof(BlueprintReference) && val is BlueprintReference bpRef)
        {
            ImGui.TextUnformatted(prop.Name);
            bool isShared = bpRef.Mode == BlueprintStorageMode.SharedAsset;
            if (ImGui.RadioButton("Embedded", !isShared))
            {
                bpRef.Mode = BlueprintStorageMode.Embedded;
                modified = true;
            }
            ImGui.SameLine();
            if (ImGui.RadioButton("Shared (.rbp)", isShared))
            {
                bpRef.Mode = BlueprintStorageMode.SharedAsset;
                modified = true;
            }

            if (ImGui.Button("Open Blueprint Editor", new Vector2(-1, 0)))
            {
                globalRouter.ActivateView("rpgc://views/blueprint_editor", bpRef).OnSuccess(view =>
                {
                    if (view is IEditorUiWindow win)
                        EditorWindowManager.Open(win, MainEditorUiWindow.WindowGroup);
                });
            }
            var resolvedGraph = bpRef.ResolveGraph(assetManager);
            if (resolvedGraph != null)
            {
                var exposedParams = resolvedGraph.Parameters.Where(p => p.IsExposed).ToList();
                if (exposedParams.Count > 0)
                {
                    ImGui.SeparatorText("Exposed Blueprint Variables");
                    foreach (var bpParam in exposedParams)
                    {
                        var desc = bpParam.GetDescriptor(typesRegistry);
                        if(desc is EditableControlPropertyDescriptor propertyDescriptor)
                            DrawActionProperty(propertyDescriptor);
                    }
                }
            }
        }
        else if (prop.Type.IsEnum && val != null)
        {
            if (ImGui.BeginCombo(prop.Name, val.ToString()))
            {
                foreach (var enumVal in Enum.GetValues(prop.Type))
                {
                    if (ImGui.Selectable(enumVal.ToString(), enumVal.Equals(val)))
                    {
                        prop.Set(enumVal);
                        modified = true;
                    }
                }
                ImGui.EndCombo();
            }
        }

        return modified;
    }
    
    public bool DrawViewport(ActorTriggerFeatureData feature, IActorViewportContext viewport)
    {
        bool modified = false;
        for (int i = 0; i < feature.Zones.Count; i++)
        {
            var zone = feature.Zones[i];
            var rect = zone.LocalBounds;
            bool isActiveZone = SelectedZoneIndex == i;

            System.Numerics.Vector4 color = isActiveZone
                ? new System.Numerics.Vector4(0.20f, 0.95f, 0.55f, 1.0f)
                : new System.Numerics.Vector4(0.95f, 0.80f, 0.15f, 0.85f);

            if (viewport.DrawInteractiveBox(i, ref rect, color, $"{zone.Name} [{zone.EventType}]", allowInteraction: isActiveZone))
            {
                zone.LocalBounds = rect;
                modified = true;
            }
        }
        return modified;
    }
}