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

using System.Numerics;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.Factories;
using RPGCreator.SDK.GameUI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.SDK.Inputs;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.RuntimeLib.GameUI;

[EngineService(typeof(IUiManager))]
public class UiManager : IUiManager
{
    private const float DragThreshold = 5f;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly IAssetManager _assetManager;
    private readonly IGuiControlFactory _controlFactory;
    private readonly ISerializerService _serializerService;

    public IUiRendererContext UiRendererContext { get; private set; }

    private IMouseState? _mouseState;
    private bool _isInitialized;

    private readonly Dictionary<Ulid, List<Ulid>> _definitionToInstanceIds = [];
    private readonly Dictionary<Ulid, UiWidgetInstance> _openedWidgets = [];

    private BaseControl? _lastHoveredControl;
    private BaseControl? _focusedControl;
    private BaseControl? _pressedControl;
    private BaseControl? _draggedControl;
    private Vector2 _lastMouseDownPosition;

    public UiManager(
        GraphicsDevice graphicsDevice,
        SpriteBatch spriteBatch,
        IAssetManager assetManager,
        IGuiControlFactory controlFactory,
        IGuiActionRegistry actionRegistry,
        ISerializerService serializerService,
        IFontService fontService)
    {
        _graphicsDevice = graphicsDevice;
        _assetManager = assetManager;
        _controlFactory = controlFactory;
        _actionRegistry = actionRegistry;
        _serializerService = serializerService;
        UiRendererContext = new FnaUiRendererContext(spriteBatch, fontService);
    }

    public void Initialize(IMouseState mouseState, IUiRendererContext? uiRendererContext = null)
    {
        if (_isInitialized)
            return;

        _mouseState = mouseState;
        if (uiRendererContext != null)
            UiRendererContext = uiRendererContext;

        _mouseState.ButtonDown += OnMouseButtonDown;
        _mouseState.ButtonUp += OnMouseButtonUp;
        _mouseState.Clicked += OnMouseClicked;
        _mouseState.DoubleClicked += OnMouseDoubleClicked;
        _mouseState.Moved += OnMouseMoved;
        _mouseState.WheelScrolled += OnMouseWheelScrolled;

        _isInitialized = true;
    }

    /// <summary>
    /// Instantiates and displays a <see cref="UiWidgetDefinition"/> asset on screen.
    /// </summary>
    public UiWidgetInstance? OpenWidget(Ulid widgetAssetId, Arch.Core.Entity ownerEntity = default, Arch.Core.Entity targetEntity = default)
    {
        var res = _assetManager.GetAsset<UiWidgetDefinition>(widgetAssetId);
        if (res.IsFailure || res.Value.RootNode == null)
            return null;

        var definition = res.Value;

        var instance = new UiWidgetInstance(definition)
        {
            OwnerEntity = ownerEntity,
            TargetEntity = targetEntity
        };

        foreach (var childDto in definition.RootNode.Children)
        {
            var ctrl = childDto.ToControl(_controlFactory, _serializerService.JsonOptions, _actionRegistry);
            if (ctrl != null)
            {
                ctrl.WidgetInstance = instance;
                
                instance.RootControls.Add(ctrl);
                ctrl.CallAddedAsRoot();
            }
        }
        
        _openedWidgets[instance.InstanceId] = instance;

        if (!_definitionToInstanceIds.TryGetValue(definition.AssetId, out var list))
        {
            list = [];
            _definitionToInstanceIds.Add(definition.AssetId, list);
        }
        list.Add(instance.InstanceId);

        return instance;
    }

    public IReadOnlyList<UiWidgetInstance> GetOpenWidgets() => [.. _openedWidgets.Values];

    public void CloseWidget(UiWidgetInstance? instance)
    {
        if (instance == null)
            return;

        if (_openedWidgets.Remove(instance.InstanceId))
        {
            foreach (var control in instance.RootControls)
            {
                control.CallRemovedAsRoot();
            }
            
            var definitionId = instance.Definition.AssetId;

            if (!_definitionToInstanceIds.TryGetValue(definitionId, out var list)) return;
            
            list.Remove(instance.InstanceId);
            if(list.Count <= 0)
                _definitionToInstanceIds.Remove(definitionId);
        }
    }

    /// <summary>
    /// Closes and removes all controls belonging to a <see cref="UiWidgetDefinition"/>.
    /// </summary>
    public void CloseWidget(Ulid widgetAssetIdOrInstanceId)
    {
        if (!_definitionToInstanceIds.TryGetValue(widgetAssetIdOrInstanceId, out var list))
        {
            if (!_openedWidgets.TryGetValue(widgetAssetIdOrInstanceId, out var widget))
                return;
            
            CloseWidget(widget);
            return;
        }

        foreach (var instanceId in list.ToArray())
        {
            CloseWidget(instanceId);
        }
    }

    public void Update(double elapsedTime)
    {
        if(_openedWidgets.Count <= 0)
            return;
        
        var viewport = _graphicsDevice.Viewport;
        var screenRect = new Rect(0, 0, viewport.Width, viewport.Height);

        foreach (var widget in _openedWidgets.Values)
        {
            widget.Update(elapsedTime, viewport, screenRect);
        }
    }

    public void Draw()
    {
        if (_openedWidgets.Count <= 0)
            return;

        if (UiRendererContext is FnaUiRendererContext fnaRenderer)
            fnaRenderer.Begin();

        foreach (var widget in _openedWidgets.Values)
        {
            if (!widget.IsVisible) continue;
            widget.Draw(UiRendererContext);
        }

        UiRendererContext.Execute();
    }

    private BaseControl? FindControlAt(Vector2 position)
    {
        foreach (var widget in _openedWidgets.Values)
        {
            if(!widget.IsVisible)
                continue;

            var hit = widget.FindControlAt(position);
            if (hit != null)
                return hit;
        }

        return null;
    }
    
    private readonly IGuiActionRegistry _actionRegistry;

    public bool IsWidgetOpen(Ulid widgetDefinitionIdOrInstanceId)
    {
        return _definitionToInstanceIds.ContainsKey(widgetDefinitionIdOrInstanceId) || _openedWidgets.ContainsKey(widgetDefinitionIdOrInstanceId);
    }

    public bool IsGamePausedByUi => _openedWidgets.Values.Any(w => w.IsVisible && w.Definition.PauseGameWhenOpen);

    #region Mouse Events

    private void OnMouseButtonDown(MouseButton button)
    {
        if (_mouseState == null) return;
        Vector2 mousePos = _mouseState.Position;
        _pressedControl = FindControlAt(mousePos);
        _pressedControl?.CallMouseDown(button);
        _lastMouseDownPosition = mousePos;
    }

    private void OnMouseButtonUp(MouseButton button)
    {
        if (_draggedControl != null)
        {
            _draggedControl.CallDragEnd();
            _draggedControl = null;
        }

        if (_pressedControl != null)
        {
            _pressedControl.CallMouseUp(button);

            // If the mouse was released over the same control that was pressed, it's a valid Click!
            if (_mouseState != null && FindControlAt(_mouseState.Position) == _pressedControl)
            {
                if (button == MouseButton.Left)
                {
                    if (_focusedControl != _pressedControl)
                        _focusedControl?.CallFocusLost();

                    _focusedControl = _pressedControl;
                    _focusedControl?.CallFocusGain();
                }

                _pressedControl.CallMouseClick(button);
            }

            _pressedControl = null;
        }
    }

    private void OnMouseClicked(MouseButton button)
    {
        if (_mouseState == null) return;
        Vector2 mousePos = _mouseState.Position;
        BaseControl? clickedControl = FindControlAt(mousePos);

        if (clickedControl != _pressedControl)
            return;

        if (button == MouseButton.Left)
        {
            if (_focusedControl != clickedControl)
                _focusedControl?.CallFocusLost();

            _focusedControl = clickedControl;
            _focusedControl?.CallFocusGain();
        }

        clickedControl?.CallMouseClick(button);
    }

    private void OnMouseDoubleClicked(MouseButton button)
    {
        if (_mouseState == null) return;
        Vector2 mousePos = _mouseState.Position;
        BaseControl? clickedControl = FindControlAt(mousePos);

        if (clickedControl == _pressedControl)
            clickedControl?.CallMouseDoubleClick(button);
    }

    private void OnMouseMoved(Vector2 deltaPosition)
    {
        if (_mouseState == null) return;
        Vector2 mousePos = _mouseState.Position;
        BaseControl? hoveredControl = FindControlAt(mousePos);

        if (hoveredControl != _lastHoveredControl)
        {
            _lastHoveredControl?.CallMouseLeave();
            hoveredControl?.CallMouseEnter();
            _lastHoveredControl = hoveredControl;
        }

        if (_pressedControl != null)
        {
            if (_draggedControl == null && Vector2.Distance(mousePos, _lastMouseDownPosition) >= DragThreshold)
            {
                _draggedControl = _pressedControl;
                _draggedControl.CallDragStart();
            }

            _draggedControl?.CallDragMove(deltaPosition);
        }

        hoveredControl?.CallMouseMove(deltaPosition);
    }

    private void OnMouseWheelScrolled(int delta)
    {
        _lastHoveredControl?.CallMouseWheelScroll(delta);
    }

    #endregion
}