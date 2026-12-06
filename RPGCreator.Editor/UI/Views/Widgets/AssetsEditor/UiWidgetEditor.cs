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
using System.Numerics;
using Hexa.NET.ImGui;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.GameUI.Enums;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Registry;
using RPGCreator.Shared.Types;
using ImGuiExt = RPGCreator.Editor.ImGuiLib.ImGuiExt;

namespace RPGCreator.Editor.UI.Views.Widgets.AssetsEditor;


public class UiWidgetEditor(
    IEditorViewContext context,
    EditorViewDefinition definition,
    UiWidgetEditorController controller,
    IDynamicVariableRegistry dynamicVariableRegistry)
    : ComplexEditorUiWindowBase<UiWidgetEditorController>(context, definition, controller)
{
    private const string DragDropPaletteType = "DND_PALETTE_CONTROL_TYPE";
    private const string DragDropHierarchyType = "DND_HIERARCHY_REPARENT";

    private Type? _draggedPaletteControlType = null;
    private BaseControl? _draggedHierarchyControl = null;
    private (BaseControl Child, BaseControl? NewParent)? _pendingReparent = null;
    
    private EditableControlPropertyDescriptor? _activeTextModalDescriptor;

    public override void OnActivate(object? args)
    {
        if (args is not UiWidgetDefinition widget)
        {
            Logger.Once.Error("Invalid UiWidgetDefinition provided to UiWidgetEditor.");
            Close();
            return;
        }

        Controller.Setup(widget);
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

        if (ImGui.Begin(Name, ref IsOpenInternal, Controller.Model.IsDirty ? ImGuiWindowFlags.UnsavedDocument : ImGuiWindowFlags.None))
        {
            Controller.RenderControlsToTarget();


            if (ImGui.BeginTable("##UiWidgetEditor_MainTable", 3, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable, new Vector2(0, -_footerHeight)))
            {
                ImGui.TableSetupColumn("##LeftPaletteAndHierarchy", ImGuiTableColumnFlags.WidthFixed, 250f);
                ImGui.TableSetupColumn("##CenterCanvas", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("##RightInspector", ImGuiTableColumnFlags.WidthFixed, 340f);

                ImGui.TableNextColumn();
                DrawPaletteAndHierarchyColumn();

                ImGui.TableNextColumn();
                DrawRenderTargetCanvasColumn();

                ImGui.TableNextColumn();
                DrawRealControlInspectorColumn();

                ImGui.EndTable();
            }

            ImGui.Separator();

            if (ImGui.Button("Save", ImGuiExt.ButtonType.Success))
            {
                Controller.Save();
            }

            ImGui.SameLine();
            if (ImGui.Button("Close"))
            {
                Close();
            }
        }
        ImGui.End();
    }

    private unsafe void DrawPaletteAndHierarchyColumn()
    {
        ImGui.SeparatorText("Controls Palette");

        if (ImGui.Button("Browse All Controls...", new Vector2(-1, 28)))
        {
            OpenControlBrowserModal();
        }
        ImGui.SetItemTooltip("Open the searchable list of all available UI controls.");

        ImGui.TextDisabled("Recent Controls (Max 5):");

        var recentTypes = Controller.Model.RecentControlTypes;
        for (int i = 0; i < recentTypes.Count; i++)
        {
            var controlType = recentTypes[i];
            string displayName = Controller.GetControlDisplayName(controlType);

            ImGui.PushID(i);

            if (ImGui.Button($"+ {displayName}", new Vector2(-1, 26)))
            {
                Controller.CreateAndAddControl(controlType, new Vector2(64, 64), Controller.Model.SelectedControl);
            }

            if (ImGui.BeginDragDropSource(ImGuiDragDropFlags.None))
            {
                _draggedPaletteControlType = controlType;
                int dummy = i;
                ImGui.SetDragDropPayload(DragDropPaletteType, &dummy, sizeof(int));
                ImGui.Text($"Drop '{displayName}' onto Canvas");
                ImGui.EndDragDropSource();
            }

            ImGui.PopID();
        }

        ImGui.SeparatorText("Hierarchy (Drag to Reparent)");

        ImGui.BeginChild("##HierarchyTreeScroll", new Vector2(0, -_footerHeight), ImGuiChildFlags.Borders);

        if (ImGui.Selectable("[Canvas Root]", Controller.Model.SelectedControl == null))
        {
            Controller.Model.SelectedControl = null;
        }

        if (ImGui.BeginDragDropTarget())
        {
            ImGuiPayloadPtr payload = ImGui.AcceptDragDropPayload(DragDropHierarchyType);
            if (payload.Handle != null && _draggedHierarchyControl != null)
            {
                _pendingReparent = (_draggedHierarchyControl, null);
                _draggedHierarchyControl = null;
            }
            ImGui.EndDragDropTarget();
        }

        for (int i = 0; i < Controller.Model.RootControls.Count; i++)
        {
            DrawControlHierarchyNode(Controller.Model.RootControls[i], i);
        }

        // Apply deferred reparenting outside of the tree iteration so we never mutate Children while iterating
        if (_pendingReparent.HasValue)
        {
            Controller.ReparentControl(_pendingReparent.Value.Child, _pendingReparent.Value.NewParent);
            _pendingReparent = null;
        }

        ImGui.EndChild();
    }

    private void OpenControlBrowserModal()
    {
        Controller.Model.ControlBrowserSearchQuery = string.Empty;

        ImModal.Show("Browse All UI Controls", () =>
        {
            ImGui.SetNextItemWidth(420f);
            ImGui.InputTextWithHint("##ControlSearch", "Search control by name or description...", ref Controller.Model.ControlBrowserSearchQuery, 128);
            ImGui.Separator();

            var allControls = Controller.GetAllAvailableControls();
            string query = Controller.Model.ControlBrowserSearchQuery;

            if (ImGui.BeginTable("##AllControlsBrowserTable", 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY, new Vector2(480f, 300f)))
            {
                ImGui.TableSetupColumn("Control", ImGuiTableColumnFlags.WidthFixed, 160f);
                ImGui.TableSetupColumn("Description", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableHeadersRow();

                foreach (var (displayName, description, controlType) in allControls)
                {
                    if (!string.IsNullOrWhiteSpace(query) &&
                        !displayName.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                        !description.Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    if (ImGui.Selectable($"{displayName}##{controlType.FullName}", false, ImGuiSelectableFlags.SpanAllColumns))
                    {
                        Controller.CreateAndAddControl(controlType, new Vector2(64, 64), Controller.Model.SelectedControl);
                        ImModal.CloseCurrent();
                    }

                    ImGui.TableNextColumn();
                    ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled));
                    ImGui.TextEllipsis(string.IsNullOrWhiteSpace(description) ? "No description" : description);
                    ImGui.PopStyleColor();
                }

                ImGui.EndTable();
            }
        });
    }

    private unsafe void DrawControlHierarchyNode(BaseControl control, int idx)
    {
        ImGui.PushID($"{control.Name}_{idx}");

        var visibleChildren = control.Children.Where(c => !c.IsInternal).ToList();

        ImGuiTreeNodeFlags flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.SpanAvailWidth;
        if (Controller.Model.SelectedControl == control)
            flags |= ImGuiTreeNodeFlags.Selected;
        if (visibleChildren.Count == 0)
            flags |= ImGuiTreeNodeFlags.Leaf;

        bool opened = ImGui.TreeNodeEx($"{control.Name} ({control.DisplayControlName})###Node", flags);

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
        {
            Controller.Model.SelectedControl = control;
        }

        if (ImGui.BeginDragDropSource(ImGuiDragDropFlags.None))
        {
            _draggedHierarchyControl = control;
            int dummy = 1;
            ImGui.SetDragDropPayload(DragDropHierarchyType, &dummy, sizeof(int));
            ImGui.Text($"Move '{control.Name}' into...");
            ImGui.EndDragDropSource();
        }

        if (ImGui.BeginDragDropTarget())
        {
            ImGuiPayloadPtr payload = ImGui.AcceptDragDropPayload(DragDropHierarchyType);
            if (payload.Handle != null && _draggedHierarchyControl != null && _draggedHierarchyControl != control)
            {
                _pendingReparent = (_draggedHierarchyControl, control);
                _draggedHierarchyControl = null;
            }
            ImGui.EndDragDropTarget();
        }

        if (opened)
        {
            for (int i = 0; i < visibleChildren.Count; i++)
            {
                DrawControlHierarchyNode(visibleChildren[i], i);
            }
            ImGui.TreePop();
        }

        ImGui.PopID();
    }

    private unsafe void DrawRenderTargetCanvasColumn()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.Text($"Resolution: {Controller.Model.ReferenceWidth}x{Controller.Model.ReferenceHeight}");
        ImGui.SameLine(0f, 16f);
        ImGui.Checkbox("Show Grid", ref Controller.Model.ShowGrid);
        ImGui.SameLine(0f, 12f);
        ImGui.Checkbox("Snap to Grid", ref Controller.Model.SnapToGrid);
        ImGui.SameLine(0f, 8f);
        ImGui.SetNextItemWidth(100f);
        if (ImGui.InputInt("px##GridSize", ref Controller.Model.GridSize, 4, 8))
        {
            Controller.Model.GridSize = Math.Clamp(Controller.Model.GridSize, 2, 256);
        }

        ImGui.BeginChild("##UmgCanvasViewport", new Vector2(0, -_footerHeight), ImGuiChildFlags.Borders, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

        var availRegion = ImGui.GetContentRegionAvail();
        var viewportTopLeft = ImGui.GetCursorScreenPos();

        float refW = Math.Max(16f, Controller.Model.ReferenceWidth);
        float refH = Math.Max(16f, Controller.Model.ReferenceHeight);

        float scale = Math.Min((availRegion.X - 20f) / refW, (availRegion.Y - 20f) / refH);
        scale = Math.Clamp(scale, 0.05f, 2.0f);

        Vector2 scaledCanvasSize = new(refW * scale, refH * scale);
        Vector2 canvasOrigin = viewportTopLeft + (availRegion - scaledCanvasSize) * 0.5f;

        ImGui.SetCursorScreenPos(canvasOrigin);
        if (Controller.Model.CanvasTextureRef.HasValue)
        {
            ImGui.Image(Controller.Model.CanvasTextureRef.Value, scaledCanvasSize);
        }

        ImGui.SetCursorScreenPos(canvasOrigin);
        ImGui.InvisibleButton("##CanvasInteractionSurface", scaledCanvasSize);
        bool isCanvasHovered = ImGui.IsItemHovered();

        // Accept Drop from Recent Controls Palette onto the Canvas
        if (ImGui.BeginDragDropTarget())
        {
            ImGuiPayloadPtr payload = ImGui.AcceptDragDropPayload(DragDropPaletteType);
            if (payload.Handle != null && _draggedPaletteControlType != null)
            {
                Vector2 mouseCanvasPos = (ImGui.GetMousePos() - canvasOrigin) / scale;
                Controller.CreateAndAddControl(_draggedPaletteControlType, mouseCanvasPos, Controller.Model.SelectedControl);
                _draggedPaletteControlType = null;
            }
            ImGui.EndDragDropTarget();
        }

        var drawList = ImGui.GetWindowDrawList();

        if (Controller.Model.ShowGrid && Controller.Model.GridSize >= 4)
        {
            DrawGridOverlay(drawList, canvasOrigin, scaledCanvasSize, refW, refH, scale, Controller.Model.GridSize);
        }

        drawList.AddRect(canvasOrigin, canvasOrigin + scaledCanvasSize, ImGui.GetColorU32(new Vector4(0.55f, 0.60f, 0.68f, 1.0f)), 0f, ImDrawFlags.None, 1.5f);

        HandleCanvasInteraction(drawList, canvasOrigin, scale, isCanvasHovered);

        ImGui.EndChild();
    }

    private static void DrawGridOverlay(ImDrawListPtr drawList, Vector2 origin, Vector2 scaledSize, float refW, float refH, float scale, int gridSize)
    {
        uint gridColor = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.08f));
        float step = gridSize * scale;
        if (step < 4f) return;

        for (float x = gridSize; x < refW; x += gridSize)
        {
            float sx = origin.X + x * scale;
            drawList.AddLine(new Vector2(sx, origin.Y), new Vector2(sx, origin.Y + scaledSize.Y), gridColor);
        }

        for (float y = gridSize; y < refH; y += gridSize)
        {
            float sy = origin.Y + y * scale;
            drawList.AddLine(new Vector2(origin.X, sy), new Vector2(origin.X + scaledSize.X, sy), gridColor);
        }
    }

    private void HandleCanvasInteraction(ImDrawListPtr drawList, Vector2 canvasOrigin, float scale, bool isCanvasHovered)
    {
        Vector2 mousePos = ImGui.GetMousePos();
        Vector2 mouseCanvasPos = (mousePos - canvasOrigin) / scale;

        var selected = Controller.Model.SelectedControl;
        bool overResizeHandle = false;

        if (selected != null)
        {
            var globalBounds = selected.Visual.GlobalBounds;
            Vector2 selMin = canvasOrigin + globalBounds.Position * scale;
            Vector2 selMax = selMin + globalBounds.Size * scale;

            uint gizmoColor = ImGui.GetColorU32(new Vector4(0.25f, 0.65f, 1.0f, 1.0f));
            drawList.AddRect(selMin, selMax, gizmoColor, 0f, ImDrawFlags.None, 2.0f);

            Vector2 handleMin = selMax - new Vector2(7f, 7f);
            Vector2 handleMax = selMax + new Vector2(5f, 5f);
            drawList.AddRectFilled(handleMin, handleMax, gizmoColor);

            overResizeHandle =
                mousePos.X >= handleMin.X && mousePos.X <= handleMax.X &&
                mousePos.Y >= handleMin.Y && mousePos.Y <= handleMax.Y;

            if (overResizeHandle && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                Controller.Model.IsResizingControl = true;
                Controller.Model.IsDraggingControl = false;
                Controller.Model.DragStartMouseCanvasPos = mouseCanvasPos;
                Controller.Model.DragStartControlPosOrSize = globalBounds.Size;
            }
        }

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            Controller.Model.IsDraggingControl = false;
            Controller.Model.IsResizingControl = false;
        }

        if (Controller.Model.IsResizingControl && selected != null)
        {
            Vector2 delta = mouseCanvasPos - Controller.Model.DragStartMouseCanvasPos;
            Vector2 rawSize = Controller.Model.DragStartControlPosOrSize + delta;
            Vector2 snappedSize = Controller.SnapVectorIfEnabled(rawSize);

            selected.SizeXUnitProperty.Set(ESizeUnitType.Pixels);
            selected.SizeYUnitProperty.Set(ESizeUnitType.Pixels);
            selected.SizeProperty.Set(new Vector2(MathF.Max(8f, snappedSize.X), MathF.Max(8f, snappedSize.Y)));
            Controller.Model.IsDirty = true;
            return;
        }

        if (Controller.Model.IsDraggingControl && selected != null)
        {
            Vector2 delta = mouseCanvasPos - Controller.Model.DragStartMouseCanvasPos;
            Vector2 rawPos = Controller.Model.DragStartControlPosOrSize + delta;
            Vector2 snappedPos = Controller.SnapVectorIfEnabled(rawPos);

            selected.PositionXUnitProperty.Set(EPositionUnitType.Pixels);
            selected.PositionYUnitProperty.Set(EPositionUnitType.Pixels);
            selected.PositionProperty.Set(snappedPos);
            Controller.Model.IsDirty = true;
            return;
        }

        if (isCanvasHovered && !overResizeHandle && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            var hit = Controller.HitTestControlAt(mouseCanvasPos);

            while (hit is { IsInternal: true, Parent: not null })
            {
                hit = hit.Parent;
            }

            Controller.Model.SelectedControl = hit;

            if (hit != null)
            {
                Controller.Model.IsDraggingControl = true;
                Controller.Model.DragStartMouseCanvasPos = mouseCanvasPos;
                Controller.Model.DragStartControlPosOrSize = hit.Visual.LocalBounds.Position;
            }
        }
    }

    private void DrawRealControlInspectorColumn()
    {
        ImGui.BeginChild("##RealInspectorScroll", new Vector2(0, -_footerHeight));

        var selected = Controller.Model.SelectedControl;
        if (selected != null)
        {
            ImGui.SeparatorText($"{selected.DisplayControlName} Properties");

            if (ImGui.Button("Delete Control", ImGuiExt.ButtonType.Error))
            {
                Controller.DeleteControl(selected);
                ImGui.EndChild();
                return;
            }

            var groupedProps = selected.GetExposedProperties()
                .Where(p => p.Name != "Parent")
                .GroupBy(p => p.Path.ToString());

            foreach (var group in groupedProps)
            {
                if (ImGui.CollapsingHeader(group.Key, ImGuiTreeNodeFlags.DefaultOpen))
                {
                    ImGui.Indent();
                    foreach (var prop in group)
                    {
                        DrawPropertyDescriptor(prop);
                    }
                    ImGui.Unindent();
                }
            }
            
            ImGui.Spacing();
            ImGui.SeparatorText("Events");

            var availableActions = Controller.GetAvailableActions();

            foreach (var evt in selected.GetExposedEvents())
            {
                ImGui.PushID($"Evt_{evt.Category}_{evt.Name}");

                string currentActionName = evt.Action?.Name ?? "None";
                if (ImGui.BeginCombo(evt.Name, currentActionName))
                {
                    if (ImGui.Selectable("None", evt.Action == null))
                    {
                        evt.Action = null;
                        Controller.Model.IsDirty = true;
                    }

                    foreach (var actionMeta in availableActions)
                    {
                        // Filter actions compatible with this event's GuiContextType
                        bool isCompatible = actionMeta.SupportedContexts.Any(c => c.IsAssignableFrom(evt.GuiContextType));
                        if (!isCompatible) continue;

                        bool isSelected = evt.Action?.GetType() == actionMeta.ActionType;
                        if (ImGui.Selectable($"{actionMeta.DisplayName}##{actionMeta.Urn}", isSelected))
                        {
                            Controller.CreateGuiAction(actionMeta.Urn).OnSuccess(instance =>
                            {
                                evt.Action = instance;
                                Controller.Model.IsDirty = true;
                            });
                        }

                        if (!string.IsNullOrWhiteSpace(actionMeta.Description))
                            ImGui.SetItemTooltip(actionMeta.Description);
                    }

                    ImGui.EndCombo();
                }

                if (!string.IsNullOrWhiteSpace(evt.Description))
                    ImGui.SetItemTooltip(evt.Description);

                if (evt.Action is RPGCreator.SDK.GameUI.Interfaces.IHasControlProperties actionWithProps &&
                    actionWithProps.EditablePropertyCount > 0)
                {
                    ImGui.Indent();
                    foreach (var actionProp in actionWithProps.GetEditableProperties())
                    {
                        DrawPropertyDescriptor(actionProp);
                    }
                    ImGui.Unindent();
                }

                ImGui.PopID();
            }

        }
        else
        {
            ImGui.SeparatorText("Widget Settings");

            if (ImGui.InputText("Widget Name", ref Controller.Model.Name, 256))
                Controller.Model.IsDirty = true;

            if (ImGui.BeginCombo("Kind", Controller.Model.Kind.ToString()))
            {
                foreach (var kind in Enum.GetValues<UiWidgetKind>())
                {
                    if (ImGui.Selectable(kind.ToString(), kind == Controller.Model.Kind))
                    {
                        Controller.Model.Kind = kind;
                        Controller.Model.IsDirty = true;
                    }
                }
                ImGui.EndCombo();
            }

            int[] res = [Controller.Model.ReferenceWidth, Controller.Model.ReferenceHeight];
            if (ImGui.InputInt2("Resolution", ref res[0]))
            {
                Controller.Model.ReferenceWidth = Math.Clamp(res[0], 16, 4096);
                Controller.Model.ReferenceHeight = Math.Clamp(res[1], 16, 4096);
                Controller.Model.IsDirty = true;
            }

            if (ImGui.InputInt("Z-Order", ref Controller.Model.ZOrder))
                Controller.Model.IsDirty = true;

            if (ImGui.Checkbox("Pause Game When Open", ref Controller.Model.PauseGameWhenOpen))
                Controller.Model.IsDirty = true;

            if (ImGui.Checkbox("Capture Player Input", ref Controller.Model.CapturePlayerInput))
                Controller.Model.IsDirty = true;
        }

        ImGui.EndChild();
    }

    private void DrawPropertyDescriptor(ControlPropertyDescriptor descriptor)
    {
        ImGui.PushID($"{descriptor.Path}_{descriptor.Name}");

        bool isReadOnly = descriptor is not EditableControlPropertyDescriptor;
        var editable = descriptor as EditableControlPropertyDescriptor;
        var val = descriptor.Get();

        ImGui.BeginDisabled(isReadOnly);

        if (descriptor.Type == typeof(string))
        {
            string str = (val as string) ?? string.Empty;
            bool isTextProp = descriptor.Name.Equals("Text", StringComparison.OrdinalIgnoreCase);

            if (isTextProp)
                ImGui.SetNextItemWidth(ImGui.CalcItemWidth() - 32f);

            if (ImGui.InputText(descriptor.Name, ref str, 512) && editable != null)
            {
                editable.Set(str);
                Controller.Model.IsDirty = true;
            }

            if (isTextProp && editable != null)
            {
                ImGui.SameLine();
                if (ImGui.Button("...##OpenAdvancedTextEditor", new Vector2(26f, 0)))
                {
                    GlobalRouter.ActivateView(
                        "rpgc://views/ui_widget_text_advanced_editor",
                        new UiWidgetTextAdvancedEditorArg(str, newText =>
                        {
                            editable.Set(newText);
                            Controller.Model.IsDirty = true;
                        })).OnSuccess(view =>
                    {
                        ImModal.Show("Advanced Text Editor", ()=>view.Draw());
                    });
                }
                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip("Open Advanced Dynamic Text Editor");
                }
            }
        }
        else if (descriptor.Type == typeof(bool) && val is bool bVal)
        {
            if (ImGui.Checkbox(descriptor.Name, ref bVal) && editable != null)
            {
                editable.Set(bVal);
                Controller.Model.IsDirty = true;
            }
        }
        else if (descriptor.Type == typeof(float) && val is float fVal)
        {
            if (ImGui.DragFloat(descriptor.Name, ref fVal, 0.5f) && editable != null)
            {
                editable.Set(fVal);
                Controller.Model.IsDirty = true;
            }
        }
        else if (descriptor.Type == typeof(int) && val is int iVal)
        {
            if (ImGui.DragInt(descriptor.Name, ref iVal, 1f) && editable != null)
            {
                editable.Set(iVal);
                Controller.Model.IsDirty = true;
            }
        }
        else if (descriptor.Type == typeof(Vector2) && val is Vector2 v2Val)
        {
            if (ImGui.DragFloat2(descriptor.Name, ref v2Val, 1f) && editable != null)
            {
                editable.Set(v2Val);
                Controller.Model.IsDirty = true;
            }
        }
        else if (descriptor.Type == typeof(Color) && val is Color cVal)
        {
            Vector4 col4 = new(cVal.R / 255f, cVal.G / 255f, cVal.B / 255f, cVal.A / 255f);
            if (ImGui.ColorEdit4(descriptor.Name, ref col4) && editable != null)
            {
                editable.Set(new Color(
                    (byte)(col4.X * 255f),
                    (byte)(col4.Y * 255f),
                    (byte)(col4.Z * 255f),
                    (byte)(col4.W * 255f)));
                Controller.Model.IsDirty = true;
            }
        }
        else if (descriptor.Type.IsEnum && val != null)
        {
            if (ImGui.BeginCombo(descriptor.Name, val.ToString()))
            {
                foreach (var enumOpt in Enum.GetValues(descriptor.Type))
                {
                    if (ImGui.Selectable(enumOpt.ToString(), enumOpt.Equals(val)) && editable != null)
                    {
                        editable.Set(enumOpt);
                        Controller.Model.IsDirty = true;
                    }
                }
                ImGui.EndCombo();
            }
        }else if (descriptor.Type == typeof(RPGCreator.SDK.Assets.Blueprints.BlueprintReference) &&
                  val is RPGCreator.SDK.Assets.Blueprints.BlueprintReference bpRef)
        {
            DrawBlueprintReferenceInspector(bpRef);
        }

        ImGui.EndDisabled();

        if (!string.IsNullOrWhiteSpace(descriptor.Description))
        {
            ImGui.SetItemTooltip(descriptor.Description);
        }

        ImGui.PopID();
    }
    
    private void DrawBlueprintReferenceInspector(RPGCreator.SDK.Assets.Blueprints.BlueprintReference bpRef)
    {
        int modeInt = (int)bpRef.Mode;
        if (ImGui.RadioButton("Embedded (Unique)", ref modeInt, (int)RPGCreator.SDK.Assets.Blueprints.BlueprintStorageMode.Embedded))
        {
            bpRef.Mode = RPGCreator.SDK.Assets.Blueprints.BlueprintStorageMode.Embedded;
            bpRef.EmbeddedGraph ??= RPGCreator.SDK.Assets.Blueprints.BlueprintGraphData.CreateWithStartNode();
            Controller.Model.IsDirty = true;
        }
        ImGui.SameLine();
        if (ImGui.RadioButton("Shared Asset (.rbp)", ref modeInt, (int)RPGCreator.SDK.Assets.Blueprints.BlueprintStorageMode.SharedAsset))
        {
            bpRef.Mode = RPGCreator.SDK.Assets.Blueprints.BlueprintStorageMode.SharedAsset;
            Controller.Model.IsDirty = true;
        }

        if (bpRef.Mode == RPGCreator.SDK.Assets.Blueprints.BlueprintStorageMode.Embedded)
        {
            if (ImGui.Button("Open Blueprint Editor", new Vector2(-1, 28)))
            {
                bpRef.EmbeddedGraph ??= RPGCreator.SDK.Assets.Blueprints.BlueprintGraphData.CreateWithStartNode();
                GlobalRouter.ActivateView("rpgc://views/blueprint_editor", bpRef).OnSuccess(view =>
                {
                    if (view is IEditorUiWindow win)
                        EditorWindowManager.Open(win, MainEditorUiWindow.WindowGroup);
                });
            }
        }
        else
        {
            // Shared Asset selector + Open button
            var sharedBlueprints = Controller.GetAllSharedBlueprints();
            var currentBp = sharedBlueprints.FirstOrDefault(b => b.AssetId == bpRef.SharedAssetId);
            string preview = currentBp != null ? currentBp.Name : "Select Shared Blueprint...";

            if (ImGui.BeginCombo("##SharedBpCombo", preview))
            {
                foreach (var bp in sharedBlueprints)
                {
                    if (ImGui.Selectable($"{bp.Name}##{bp.AssetId}", bp.AssetId == bpRef.SharedAssetId))
                    {
                        bpRef.SharedAssetId = bp.AssetId;
                        Controller.Model.IsDirty = true;
                    }
                }
                ImGui.EndCombo();
            }

            if (bpRef.SharedAssetId != Ulid.Empty && ImGui.Button("Edit Shared Blueprint", new Vector2(-1, 28)))
            {
                GlobalRouter.ActivateView("rpgc://views/blueprint_editor", bpRef).OnSuccess(view =>
                {
                    if (view is IEditorUiWindow win)
                        EditorWindowManager.Open(win, MainEditorUiWindow.WindowGroup);
                });
            }
        }
    }

}