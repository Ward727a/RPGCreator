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
using System.Numerics;
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.RuntimeLib.FNA;
using RPGCreator.RuntimeLib.GameUI;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Factories;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.GameUI.Core;
using RPGCreator.SDK.GameUI.Enums;
using RPGCreator.SDK.GameUI.Events.Actions;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

using XnaColor = Microsoft.Xna.Framework.Color;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class UiWidgetEditorController(
    UiWidgetEditorModel model,
    IAssetManager assetManager,
    IGuiControlFactory controlFactory,
    ISerializerService serializerService,
    GraphicsDevice graphicsDevice,
    IFontService fontService,
    SpriteBatch spriteBatch,
    RenderTargetManager renderTargetManager,
    IGuiActionRegistry actionRegistry,
    ImGuiRenderer imGuiRenderer)
{
    private const int MaxRecentControls = 5;

    public readonly UiWidgetEditorModel Model = model;
    private static readonly StringName CanvasTargetName = new("UiWidgetEditorCanvas");
    private readonly FnaUiRendererContext _fnaUiRenderer = new(spriteBatch, fontService);

    private List<(string DisplayName, string Description, Type ControlType)>? _allAvailableControls;
    
    public IReadOnlyCollection<GuiActionMeta> GetAvailableActions() => actionRegistry.Actions;
    public Result<IGuiAction> CreateGuiAction(URN actionUrn) => actionRegistry.CreateAction(actionUrn);

    /// <summary>
    /// Discovers all non-abstract <see cref="BaseControl"/> classes across loaded RPGCreator assemblies.
    /// </summary>
    public IReadOnlyList<(string DisplayName, string Description, Type ControlType)> GetAllAvailableControls()
    {
        if (_allAvailableControls != null)
            return _allAvailableControls;

        _allAvailableControls = [];

        var controlTypes = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.FullName != null && a.FullName.StartsWith("RPGCreator"))
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(BaseControl).IsAssignableFrom(t));

        foreach (var type in controlTypes)
        {
            var sampleRes = controlFactory.CreateControl(type);
            if (sampleRes.IsSuccess && sampleRes.Value != null)
            {
                _allAvailableControls.Add((sampleRes.Value.DisplayControlName, sampleRes.Value.Description, type));
            }
            else
            {
                _allAvailableControls.Add((type.Name, string.Empty, type));
            }
        }

        // Seed RecentControlTypes with up to 5 controls if empty
        if (Model.RecentControlTypes.Count == 0)
        {
            foreach (var item in _allAvailableControls.Take(MaxRecentControls))
            {
                Model.RecentControlTypes.Add(item.ControlType);
            }
        }

        return _allAvailableControls;
    }

    public string GetControlDisplayName(Type controlType)
    {
        var match = GetAllAvailableControls().FirstOrDefault(c => c.ControlType == controlType);
        return !string.IsNullOrEmpty(match.DisplayName) ? match.DisplayName : controlType.Name;
    }

    public void RecordRecentControl(Type controlType)
    {
        Model.RecentControlTypes.Remove(controlType);
        Model.RecentControlTypes.Insert(0, controlType);

        if (Model.RecentControlTypes.Count > MaxRecentControls)
        {
            Model.RecentControlTypes.RemoveRange(MaxRecentControls, Model.RecentControlTypes.Count - MaxRecentControls);
        }
    }

    public void Setup(UiWidgetDefinition widget)
    {
        Clear();

        Model.Widget = widget;
        Model.Name = widget.Name;
        Model.Description = widget.Description;
        Model.Kind = widget.Kind;
        Model.ZOrder = widget.ZOrder;
        Model.PauseGameWhenOpen = widget.PauseGameWhenOpen;
        Model.CapturePlayerInput = widget.CapturePlayerInput;
        Model.ReferenceWidth = Math.Max(16, widget.ReferenceWidth);
        Model.ReferenceHeight = Math.Max(16, widget.ReferenceHeight);

        EnsureRenderTargetResolution();
        GetAllAvailableControls();

        if (widget.RootNode != null)
        {
            foreach (var childDto in widget.RootNode.Children)
            {
                var ctrl = childDto.ToControl(controlFactory, serializerService.JsonOptions, actionRegistry);
                if (ctrl != null)
                {
                    Model.RootControls.Add(ctrl);
                }
            }
        }

        Model.IsDirty = false;
    }

    public void EnsureRenderTargetResolution()
    {
        int w = Math.Clamp(Model.ReferenceWidth, 16, 4096);
        int h = Math.Clamp(Model.ReferenceHeight, 16, 4096);

        if (Model.CanvasRenderTarget != null &&
            Model.CanvasRenderTarget.Width == w &&
            Model.CanvasRenderTarget.Height == h)
        {
            return;
        }

        if (Model.CanvasTextureRef.HasValue)
        {
            imGuiRenderer.UnbindTexture(Model.CanvasTextureRef.Value);
            Model.CanvasTextureRef = null;
        }

        var newTarget = new RenderTarget2D(graphicsDevice, w, h);
        Model.CanvasRenderTarget = renderTargetManager.SwitchAndDestroyTarget2D(CanvasTargetName, newTarget);
        Model.CanvasTextureRef = imGuiRenderer.BindTexture(Model.CanvasRenderTarget);
    }

    public void RenderControlsToTarget()
    {
        EnsureRenderTargetResolution();
        if (Model.CanvasRenderTarget == null)
            return;

        var referenceScreenRect = new Rect(0, 0, Model.ReferenceWidth, Model.ReferenceHeight);
        foreach (var root in Model.RootControls)
        {
            root.UpdateControl(ImGui.GetIO().DeltaTime, referenceScreenRect, referenceScreenRect);
        }

        var previousTargets = graphicsDevice.GetRenderTargets();
        graphicsDevice.SetRenderTarget(Model.CanvasRenderTarget);
        graphicsDevice.Clear(new XnaColor(28, 30, 36, 255));

        _fnaUiRenderer.Begin();
        foreach (var root in Model.RootControls)
        {
            if (root.IsVisible)
            {
                root.DrawControl(_fnaUiRenderer);
            }
        }
        _fnaUiRenderer.Execute();

        graphicsDevice.SetRenderTargets(previousTargets);
    }

    public Vector2 SnapVectorIfEnabled(Vector2 value)
    {
        if (!Model.SnapToGrid || Model.GridSize <= 1)
            return new Vector2(MathF.Round(value.X), MathF.Round(value.Y));

        float g = Model.GridSize;
        return new Vector2(
            MathF.Round(value.X / g) * g,
            MathF.Round(value.Y / g) * g);
    }

    public BaseControl? CreateAndAddControl(Type controlType, Vector2 canvasPos, BaseControl? parent = null)
    {
        var res = controlFactory.CreateControl(controlType);
        if (res.IsFailure || res.Value == null)
        {
            ImNotify.Show("Error!", res.Error, NotifyType.Error, 4f);
            return null;
        }

        RecordRecentControl(controlType);

        var control = res.Value;
        control.GetExposedProperties();
        control.Name = $"{control.DisplayControlName}_{CountAllControls() + 1}";

        control.PositionXUnitProperty.Set(EPositionUnitType.Pixels);
        control.PositionYUnitProperty.Set(EPositionUnitType.Pixels);
        control.SizeXUnitProperty.Set(ESizeUnitType.Pixels);
        control.SizeYUnitProperty.Set(ESizeUnitType.Pixels);

        Vector2 localPos = parent != null
            ? canvasPos - parent.Visual.GlobalBounds.Position
            : canvasPos;

        control.PositionProperty.Set(SnapVectorIfEnabled(localPos));

        if (control.Visual.Width <= 0 || control.Visual.Height <= 0 || control is TestControl)
        {
            control.SizeProperty.Set(new Vector2(160, 48));
        }

        if (parent != null)
            parent.AddChild(control);
        else
            Model.RootControls.Add(control);

        Model.SelectedControl = control;
        Model.IsDirty = true;
        return control;
    }

    /// <summary>
    /// Reparents <paramref name="child"/> under <paramref name="newParent"/> (or moves it to the Canvas Root if <paramref name="newParent"/> is null).
    /// Preserves the control's global visual position on screen!
    /// </summary>
    public bool ReparentControl(BaseControl child, BaseControl? newParent)
    {
        if (child == newParent || child.Parent == newParent)
            return false;

        // Prevent circular parenting (cannot parent a control into one of its own descendants!)
        var cursor = newParent;
        while (cursor != null)
        {
            if (cursor == child)
            {
                ImNotify.Show("Invalid Hierarchy", "Cannot parent a control inside one of its own children.", NotifyType.Warning, 3f);
                return false;
            }
            cursor = cursor.Parent;
        }

        Vector2 previousGlobalPos = child.Visual.GlobalBounds.Position;

        // Detach from old parent or RootControls
        if (child.Parent != null)
        {
            child.Parent.RemoveChild(child);
        }
        else
        {
            Model.RootControls.Remove(child);
        }

        // Attach to new parent or RootControls
        if (newParent != null)
        {
            newParent.AddChild(child);
            Vector2 newLocalPos = previousGlobalPos - newParent.Visual.GlobalBounds.Position;
            child.PositionXUnitProperty.Set(EPositionUnitType.Pixels);
            child.PositionYUnitProperty.Set(EPositionUnitType.Pixels);
            child.PositionProperty.Set(new Vector2(MathF.Round(newLocalPos.X), MathF.Round(newLocalPos.Y)));
        }
        else
        {
            Model.RootControls.Add(child);
            child.PositionXUnitProperty.Set(EPositionUnitType.Pixels);
            child.PositionYUnitProperty.Set(EPositionUnitType.Pixels);
            child.PositionProperty.Set(new Vector2(MathF.Round(previousGlobalPos.X), MathF.Round(previousGlobalPos.Y)));
        }

        Model.IsDirty = true;
        return true;
    }

    public void DeleteControl(BaseControl target)
    {
        if (target.Parent != null)
            target.Parent.RemoveChild(target);
        else
            Model.RootControls.Remove(target);

        if (Model.SelectedControl == target)
            Model.SelectedControl = null;

        Model.IsDirty = true;
    }

    public BaseControl? HitTestControlAt(Vector2 canvasPos)
    {
        for (int i = Model.RootControls.Count - 1; i >= 0; i--)
        {
            var hit = Model.RootControls[i].GetControlAt(canvasPos);
            if (hit != null)
                return hit;
        }
        return null;
    }

    public void Save()
    {
        Model.Widget.Name = Model.Name;
        Model.Widget.Description = Model.Description;
        Model.Widget.Kind = Model.Kind;
        Model.Widget.ZOrder = Model.ZOrder;
        Model.Widget.PauseGameWhenOpen = Model.PauseGameWhenOpen;
        Model.Widget.CapturePlayerInput = Model.CapturePlayerInput;
        Model.Widget.ReferenceWidth = Model.ReferenceWidth;
        Model.Widget.ReferenceHeight = Model.ReferenceHeight;

        var rootContainer = new UiControlNodeDto
        {
            Name = "RootCanvas",
            ControlTypeUrn = new URN("rpgc", "gameUi_control", "root")
        };

        foreach (var rootCtrl in Model.RootControls)
        {
            rootContainer.Children.Add(UiControlNodeDto.FromControl(rootCtrl, serializerService.JsonOptions));
        }

        Model.Widget.RootNode = rootContainer;

        var res = assetManager.SaveAsset(Model.Widget);
        if (res.IsFailure)
        {
            ImNotify.Show("Error!", res.Error, NotifyType.Error, 5f);
            return;
        }

        Model.IsDirty = false;
        ImNotify.Show("Saved!", $"UI Widget '{Model.Widget.Name}' saved.", NotifyType.Success, 2f);
    }

    public void Clear()
    {
        if (Model.CanvasTextureRef.HasValue)
        {
            imGuiRenderer.UnbindTexture(Model.CanvasTextureRef.Value);
            Model.CanvasTextureRef = null;
        }

        renderTargetManager.DestroyTarget2D(CanvasTargetName);
        Model.CanvasRenderTarget = null;
        Model.RootControls.Clear();
        Model.SelectedControl = null;
        Model.IsDraggingControl = false;
        Model.IsResizingControl = false;
        Model.IsDirty = false;
    }

    private int CountAllControls()
    {
        int count = 0;
        foreach (var r in Model.RootControls)
            count += 1 + r.Children.Count;
        return count;
    }
    
    public List<RPGCreator.SDK.Assets.Blueprints.BlueprintAssetDefinition> GetAllSharedBlueprints()
    {
        var list = new List<RPGCreator.SDK.Assets.Blueprints.BlueprintAssetDefinition>();
        foreach (var id in assetManager.ListAssets<RPGCreator.SDK.Assets.Blueprints.BlueprintAssetDefinition>())
            assetManager.GetAsset<RPGCreator.SDK.Assets.Blueprints.BlueprintAssetDefinition>(id).OnSuccess(list.Add);
        return list;
    }
}