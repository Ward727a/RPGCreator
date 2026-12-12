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
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using RPGCreator.Editor.Handlers;
using RPGCreator.Editor.Handlers.ActorFeatureDrawer;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.RuntimeLib.ActorFeaturesData;
using RPGCreator.SDK.Assets.Actors;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.Shared.Types;
using ImGuiExt = RPGCreator.Editor.ImGuiLib.ImGuiExt;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;

public class CharacterEditor(
    IEditorViewContext context,
    EditorViewDefinition definition,
    CharacterEditorController controller)
    : ComplexEditorUiWindowBase<CharacterEditorController>(context, definition, controller)
{
    private readonly ImGuiActorViewportContext _viewportContext = new();
    
    public override void OnActivate(object? args)
    {
        if (args is not ActorDefinition actor)
        {
            Logger.Once.Error("Invalid actor definition provided to CharacterEditor.");
            Close();
            return;
        }

        Controller.Setup(actor);
        Controller.Model.SelectionKind = CharacterHierarchySelectionKind.RootIdentity;
        Controller.Model.SelectedFeatureIndex = -1;
    }

    protected override void OnClosed()
    {
        Controller.Clear();
    }

    private readonly float _footerHeight = ImGui.CalcButtonSize("Save").Y + ImGui.GetStyle().FramePadding.Y * 3f;

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Window)
            return;

        ImGui.SetNextWindowSize(new Vector2(1180, 680), ImGuiCond.FirstUseEver);
        if (ImGui.Begin(Name, ref IsOpenInternal, Controller.Model.IsDirty ? ImGuiWindowFlags.UnsavedDocument : ImGuiWindowFlags.None))
        {
            if (ImGui.BeginTable("##CharacterEditor_3ColTable", 3, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable, new Vector2(0, -_footerHeight)))
            {
                ImGui.TableSetupColumn("Components & Features", ImGuiTableColumnFlags.WidthFixed, 240f);
                ImGui.TableSetupColumn("2D Actor Viewport", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("Details Inspector", ImGuiTableColumnFlags.WidthFixed, 340f);

                // --- LEFT COLUMN: Unreal-style Component Hierarchy ---
                ImGui.TableNextColumn();
                DrawLeftHierarchyColumn();

                // --- CENTER COLUMN: Interactive 2D Viewport (Grid + Sprite + Collider + Triggers) ---
                ImGui.TableNextColumn();
                DrawCenter2DViewportColumn();

                // --- RIGHT COLUMN: Context-Sensitive Inspector ---
                ImGui.TableNextColumn();
                DrawRightDetailsColumn();

                ImGui.EndTable();
            }

            ImGui.Separator();

            if (ImGui.Button("Save", ImGuiExt.ButtonType.Success))
            {
                Controller.Save();
            }

            ImGui.SameLine();
            if (ImGui.Button("Close", new Vector2(90, 0)))
            {
                Close();
            }
        }
        ImGui.End();
    }

    private void DrawLeftHierarchyColumn()
    {
        if (ImGui.Button("+ Add Feature", new Vector2(-1, 0)))
        {
            OpenAddFeatureModal();
        }

        ImGui.SeparatorText("Actor Hierarchy");
        ImGui.BeginChild("##ActorHierarchyList", new Vector2(0, -_footerHeight));

        // 1. Root Actor Identity
        var isRootSel = Controller.Model.SelectionKind == CharacterHierarchySelectionKind.RootIdentity;
        if (ImGui.Selectable($"[Actor] {Controller.Model.Name}###RootActorNode", isRootSel))
        {
            Controller.Model.SelectionKind = CharacterHierarchySelectionKind.RootIdentity;
            Controller.Model.SelectedFeatureIndex = -1;
        }

        // 2. Animations Component
        var isAnimSel = Controller.Model.SelectionKind == CharacterHierarchySelectionKind.Animations;
        if (ImGui.Selectable($"\t[Animations] ({Controller.Model.Animations.Count} slots)###AnimNode", isAnimSel))
        {
            Controller.Model.SelectionKind = CharacterHierarchySelectionKind.Animations;
            Controller.Model.SelectedFeatureIndex = -1;
        }

        ImGui.SeparatorText($"Attached Features ({Controller.Model.Features.Count})");

        int? removeIdx = null;
        for (var i = 0; i < Controller.Model.Features.Count; i++)
        {
            ImGui.PushID(i);
            var feature = Controller.Model.Features[i];
            var meta = Controller.GetFeatureMetadata(feature);
            var label = meta != null ? meta.DisplayName : feature.GetType().Name;

            var isFeatSel = Controller.Model.SelectionKind == CharacterHierarchySelectionKind.Feature &&
                            Controller.Model.SelectedFeatureIndex == i;
            
            if (ImGui.Selectable($"\t- {label}###Feat_{i}", isFeatSel, ImGuiSelectableFlags.AllowOverlap, new Vector2(ImGui.GetContentRegionAvail().X - 28f, 0)))
            {
                Controller.Model.SelectionKind = CharacterHierarchySelectionKind.Feature;
                Controller.Model.SelectedFeatureIndex = i;
            }

            ImGui.SameLine();
            if (ImGui.ButtonIcon(ImIcon.TrashBin))
            {
                removeIdx = i;
            }

            ImGui.PopID();
        }

        if (removeIdx.HasValue)
        {
            Controller.RemoveFeatureAt(removeIdx.Value);
            if (Controller.Model.SelectedFeatureIndex == removeIdx.Value)
            {
                Controller.Model.SelectionKind = CharacterHierarchySelectionKind.RootIdentity;
                Controller.Model.SelectedFeatureIndex = -1;
            }
        }

        ImGui.EndChild();
    }

    private void DrawCenter2DViewportColumn()
    {
        // Viewport Top Toolbar
        ImGui.TextUnformatted("Grid:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(95f);
        if (ImGui.InputInt2("##GridSize", ref Controller.Model.GridCellSize[0]))
        {
            Controller.Model.GridCellSize[0] = Math.Clamp(Controller.Model.GridCellSize[0], 4, 256);
            Controller.Model.GridCellSize[1] = Math.Clamp(Controller.Model.GridCellSize[1], 4, 256);
        }

        ImGui.SameLine();
        ImGui.Checkbox("Grid", ref Controller.Model.ShowGrid);
        ImGui.SameLine();
        ImGui.Checkbox("Collider", ref Controller.Model.ShowColliderBox);
        ImGui.SameLine();
        ImGui.Checkbox("Triggers", ref Controller.Model.ShowTriggerBoxes);
        ImGui.SameLine();
        if (ImGui.SmallButton("Reset View"))
        {
            Controller.Model.ViewportZoom = 4.0f;
            Controller.Model.ViewportPan = Vector2.Zero;
        }
        
        if (ImGui.SmallButton(Controller.Model.IsAnimPlaying ? "Pause" : "Play"))
        {
            Controller.Model.IsAnimPlaying = !Controller.Model.IsAnimPlaying;
        }

        ImGui.SameLine();
        ImGui.SetNextItemWidth(130f);
        string slotPreview = Controller.Model.PreviewAnimSlot.ToString();
        if (ImGui.BeginCombo("##PreviewSlot", slotPreview))
        {
            foreach (var slotKey in Controller.Model.Animations.Keys)
            {
                if (ImGui.Selectable(slotKey.ToString(), slotKey == Controller.Model.PreviewAnimSlot))
                    Controller.Model.PreviewAnimSlot = slotKey;
            }
            ImGui.EndCombo();
        }

        ImGui.SameLine();
        ImGui.SetNextItemWidth(95f);
        if (ImGui.BeginCombo("##PreviewDir", Controller.Model.PreviewDirection.ToString()))
        {
            foreach (var dir in Enum.GetValues<ActorDirection>())
            {
                if (ImGui.Selectable(dir.ToString(), dir == Controller.Model.PreviewDirection))
                    Controller.Model.PreviewDirection = dir;
            }
            ImGui.EndCombo();
        }

        ImGui.BeginChild("##Actor2DViewportCanvas", new Vector2(0, -_footerHeight), ImGuiChildFlags.Borders, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

        var canvasPos = ImGui.GetCursorScreenPos();
        var canvasSize = ImGui.GetContentRegionAvail();
        ImGui.InvisibleButton("##ActorViewportBtn", canvasSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);

        var isHovered = ImGui.IsItemHovered();
        var isActive = ImGui.IsItemActive();
        var io = ImGui.GetIO();
        var drawList = ImGui.GetWindowDrawList();

        drawList.PushClipRect(canvasPos, canvasPos + canvasSize, true);
        var oldFlags = drawList.Flags;
        drawList.Flags &= ~(ImDrawListFlags.AntiAliasedLines | ImDrawListFlags.AntiAliasedLinesUseTex);

        drawList.AddRectFilled(canvasPos, canvasPos + canvasSize, ImGui.GetColorU32(new Vector4(0.11f, 0.12f, 0.14f, 1f)));

        // Zoom & Pan
        if (isHovered && MathF.Abs(io.MouseWheel) > 0.001f)
        {
            Controller.Model.ViewportZoom = Math.Clamp(Controller.Model.ViewportZoom * (1.0f + io.MouseWheel * 0.15f), 1.0f, 12.0f);
        }
        if (isHovered && (ImGui.IsMouseDragging(ImGuiMouseButton.Middle) || ImGui.IsMouseDragging(ImGuiMouseButton.Right)))
        {
            Controller.Model.ViewportPan += io.MouseDelta;
        }

        var zoom = Controller.Model.ViewportZoom;
        var gridW = Math.Max(4, Controller.Model.GridCellSize[0]);
        var gridH = Math.Max(4, Controller.Model.GridCellSize[1]);

        // Origin (0,0) of the Actor is placed so the base tile (0,0 -> gridW,gridH) is centered in the viewport
        Vector2 actorOriginScreen = new(
            MathF.Round(canvasPos.X + canvasSize.X * 0.5f - (gridW * zoom) * 0.5f + Controller.Model.ViewportPan.X),
            MathF.Round(canvasPos.Y + canvasSize.Y * 0.5f - (gridH * zoom) * 0.5f + Controller.Model.ViewportPan.Y));

        // 1. Draw Configurable Grid
        if (Controller.Model.ShowGrid)
        {
            var gridCol = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.08f));
            var originTileCol = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.28f));

            for (var gx = -6; gx <= 6; gx++)
            {
                var x = actorOriginScreen.X + gx * gridW * zoom;
                drawList.AddLine(new Vector2(x, canvasPos.Y), new Vector2(x, canvasPos.Y + canvasSize.Y), gridCol);
            }
            for (var gy = -6; gy <= 6; gy++)
            {
                var y = actorOriginScreen.Y + gy * gridH * zoom;
                drawList.AddLine(new Vector2(canvasPos.X, y), new Vector2(canvasPos.X + canvasSize.X, y), gridCol);
            }

            // Highlight Base Actor Tile (0, 0 -> gridW, gridH)
            drawList.AddRect(
                actorOriginScreen,
                actorOriginScreen + new Vector2(gridW * zoom, gridH * zoom),
                originTileCol, 0f, ImDrawFlags.None, 1.5f);
        }

        // 2. Draw Actor Sprite / Portrait at (0, 0 -> gridW, gridH)
        Vector2 spriteMin = actorOriginScreen + new Vector2(
            Controller.Model.SpriteOffset.X * zoom,
            Controller.Model.SpriteOffset.Y * zoom);

        if (Controller.TryGetPreviewAnimationFrame(
                io.DeltaTime,
                out var sheetTex,
                out var uv0,
                out var uv1,
                out var frameSize,
                out _,
                out _,
                out _))
        {
            Vector2 spriteMax = spriteMin + new Vector2(frameSize.X * zoom, frameSize.Y * zoom);
            drawList.AddImage(sheetTex, spriteMin, spriteMax, uv0, uv1);

            // Subtle outline around the raw sprite frame
            drawList.AddRect(spriteMin, spriteMax, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.20f)));
        }
        else if (Controller.Model.PortraitTexture.HasValue)
        {
            Vector2 spriteMax = spriteMin + new Vector2(gridW * zoom, gridH * zoom);
            drawList.AddImage(Controller.Model.PortraitTexture.Value, spriteMin, spriteMax);
        }

        // Draw Center Crosshair (+) on the Base Tile (gridW/2, gridH/2) so you can align patrol center!
        Vector2 tileCenterScreen = actorOriginScreen + new Vector2(gridW * 0.5f * zoom, gridH * 0.5f * zoom);
        uint crossCol = ImGui.GetColorU32(new Vector4(0.2f, 0.9f, 1.0f, 0.75f));
        drawList.AddLine(tileCenterScreen - new Vector2(6f, 0f), tileCenterScreen + new Vector2(6f, 0f), crossCol, 1.5f);
        drawList.AddLine(tileCenterScreen - new Vector2(0f, 6f), tileCenterScreen + new Vector2(0f, 6f), crossCol, 1.5f);

        var selectedFeature = GetSelectedFeature();
        _viewportContext.BeginFrame(drawList, actorOriginScreen, zoom, isHovered, isActive, io);

        for (int i = 0; i < Controller.Model.Features.Count; i++)
        {
            var feature = Controller.Model.Features[i];
            _viewportContext.CurrentFeatureHash = i + 1;
            _viewportContext.IsFeatureSelected = ReferenceEquals(feature, selectedFeature);

            if (Controller.DrawFeatureViewport(feature, _viewportContext))
            {
                Controller.Model.IsDirty = true;
            }
        }

        drawList.Flags = oldFlags;
        drawList.PopClipRect();
        ImGui.EndChild();
    }

    private void DrawRightDetailsColumn()
    {
        ImGui.BeginChild("##RightDetailsInspectorChild", new Vector2(0, -_footerHeight));

        switch (Controller.Model.SelectionKind)
        {
            case CharacterHierarchySelectionKind.RootIdentity:
                DrawInfoColumn();
                break;

            case CharacterHierarchySelectionKind.Animations:
                ImGui.SeparatorText("Directional Animations");
                DrawAnimationsTab();
                break;

            case CharacterHierarchySelectionKind.Feature:
                var feat = GetSelectedFeature();
                if (feat == null)
                {
                    ImGui.TextDisabled("Select a component on the left.");
                }
                else
                {
                    var meta = Controller.GetFeatureMetadata(feat);
                    ImGui.SeparatorText(meta != null ? $"{meta.DisplayName} [{meta.Category}]" : feat.GetType().Name);
                    if (meta != null && !string.IsNullOrEmpty(meta.Description))
                    {
                        ImGui.TextDisabled(meta.Description);
                        ImGui.Spacing();
                    }

                    if (Controller.DrawFeature(feat))
                    {
                        Controller.Model.IsDirty = true;
                    }
                }
                break;
        }

        ImGui.EndChild();
    }

    private IActorFeatureData? GetSelectedFeature()
    {
        if (Controller.Model.SelectionKind == CharacterHierarchySelectionKind.Feature &&
            Controller.Model.SelectedFeatureIndex >= 0 &&
            Controller.Model.SelectedFeatureIndex < Controller.Model.Features.Count)
        {
            return Controller.Model.Features[Controller.Model.SelectedFeatureIndex];
        }
        return null;
    }

    private void OpenAddFeatureModal()
    {
        ImModal.Show("Add Character Feature", () =>
        {
            var available = Controller.GetAvailableFeaturesToAdd().ToList();
            if (available.Count == 0)
            {
                ImGui.TextDisabled("All registered features are already added to this character.");
                return;
            }

            if (ImGui.BeginTable("##AddFeatureModalTable", 3, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg))
            {
                ImGui.TableSetupColumn("Feature", ImGuiTableColumnFlags.WidthFixed, 150f);
                ImGui.TableSetupColumn("Category", ImGuiTableColumnFlags.WidthFixed, 110f);
                ImGui.TableSetupColumn("Description", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableHeadersRow();

                foreach (var (urn, _, attr) in available)
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    if (ImGui.Selectable($"{attr.DisplayName}##{urn}", false, ImGuiSelectableFlags.SpanAllColumns))
                    {
                        Controller.AddFeature(urn);
                        Controller.Model.SelectionKind = CharacterHierarchySelectionKind.Feature;
                        Controller.Model.SelectedFeatureIndex = Controller.Model.Features.Count - 1;
                        ImModal.CloseCurrent();
                    }

                    ImGui.TableNextColumn();
                    ImGui.TextDisabled(attr.Category);

                    ImGui.TableNextColumn();
                    ImGui.TextEllipsis(attr.Description);
                }

                ImGui.EndTable();
            }
        });
    }

    private void DrawInfoColumn()
    {
        ImGui.SeparatorText("Character Info");

        if (Controller.Model.PortraitTexture.HasValue)
        {
            ImGui.Image(Controller.Model.PortraitTexture.Value, new Vector2(96, 96));
        }
        else
        {
            ImGui.ColorButton("##NoPortrait", new Vector4(0.26f, 0.27f, 0.29f, 1f),
                ImGuiColorEditFlags.NoTooltip | ImGuiColorEditFlags.NoBorder | ImGuiColorEditFlags.NoDragDrop,
                new Vector2(96, 96));
        }

        ImGui.SameLine();
        if (ImGui.Button("Select Portrait"))
        {
            Controller.OpenPortraitSelector(LocalRouter);
        }
        Controller.TryDrawResourceSelector();

        if (ImGui.InputText("Name", ref Controller.Model.Name, 256))
            Controller.Model.IsDirty = true;

        if (ImGui.InputTextMultiline("Description", ref Controller.Model.Description, 2048, new Vector2(-1, 140)))
            Controller.Model.IsDirty = true;
        
        ImGui.SeparatorText("Sprite Alignment on Map Tile");
        int[] sprOff = [Controller.Model.SpriteOffset.X, Controller.Model.SpriteOffset.Y];
        if (ImGui.DragInt2("Sprite Offset (X, Y)", ref sprOff[0], 0.5f))
        {
            Controller.Model.SpriteOffset = new Point(sprOff[0], sprOff[1]);
            Controller.Model.IsDirty = true;
        }
        if (ImGui.Button("Reset Offset (0, 0)"))
        {
            Controller.Model.SpriteOffset = Point.Zero;
            Controller.Model.IsDirty = true;
        }
    }

    private void DrawAnimationsTab()
    {
        ImGui.Text("Add Animation Slot (e.g. idle, walk, run):");
        ImGui.SetNextItemWidth(80f);
        ImGui.InputText("##SlotNs", ref Controller.Model.NewAnimSlotNamespace, 64);
        ImGui.SameLine();
        ImGui.Text("://anim_slots/");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(100f);
        ImGui.InputText("##SlotName", ref Controller.Model.NewAnimSlotName, 64);
        ImGui.SameLine();
        if (ImGui.Button("Add"))
        {
            var slotUrn = new URN(Controller.Model.NewAnimSlotNamespace, "anim_slots", Controller.Model.NewAnimSlotName);
            Controller.AddAnimationSlot(slotUrn);
        }

        ImGui.Separator();

        var allSpriteAnims = Controller.GetAllSpriteAnimations();
        URN? slotToRemove = null;

        foreach (var (slotUrn, animSet) in Controller.Model.Animations)
        {
            ImGui.PushID(slotUrn.ToString());
            var open = ImGui.CollapsingHeader($"{slotUrn}###AnimSlot_{slotUrn}", ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.AllowOverlap);

            ImGui.SameLine();
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X -
                                ImGui.CalcButtonSize("Remove").X - ImGui.GetStyle().ItemSpacing.X);
            if (ImGui.SmallButton("Remove"))
            {
                slotToRemove = slotUrn;
            }

            if (open && ImGui.BeginTable($"##DirTable_{slotUrn}", 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg))
            {
                ImGui.TableSetupColumn("Direction", ImGuiTableColumnFlags.WidthFixed, 95f);
                ImGui.TableSetupColumn("Sprite Animation", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableHeadersRow();

                foreach (var dir in Enum.GetValues<ActorDirection>())
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGui.Text(dir.ToString());

                    ImGui.TableNextColumn();
                    animSet.Clips.TryGetValue(dir, out var currentAnimId);
                    var currentAnim = allSpriteAnims.FirstOrDefault(a => a.AssetId == currentAnimId);
                    var preview = currentAnim != null ? currentAnim.Name : "None (Fallback)";

                    ImGui.SetNextItemWidth(-1f);
                    if (ImGui.BeginCombo($"##DirAnim_{dir}", preview))
                    {
                        if (ImGui.Selectable("None (Fallback)", currentAnimId == Ulid.Empty))
                        {
                            animSet.Clips.Remove(dir);
                            Controller.Model.IsDirty = true;
                        }

                        foreach (var anim in allSpriteAnims)
                        {
                            if (ImGui.Selectable($"{anim.Name}##{anim.AssetId}", anim.AssetId == currentAnimId))
                            {
                                animSet.Clips[dir] = anim.AssetId;
                                Controller.Model.IsDirty = true;
                            }
                        }

                        ImGui.EndCombo();
                    }
                }

                ImGui.EndTable();
            }

            ImGui.PopID();
        }

        if (slotToRemove.HasValue)
        {
            Controller.RemoveAnimationSlot(slotToRemove.Value);
        }
    }
}