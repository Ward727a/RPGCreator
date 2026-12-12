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
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI.Enums;
using RPGCreator.SDK.GameUI.Visual;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Services.RuntimeService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.GameUI.Controls;

[EngineType("rpgc", "gameUi_control", "text_control")]
public class TextControl : BaseControl
{
    private readonly record struct TemplateSegment(bool IsVariable, string Literal, StringName VariableKey);

    private readonly IDynamicVariableRegistry? _dynamicVariableRegistry;
    private readonly List<TemplateSegment> _segments = [];
    private readonly StringBuilder _resolvedBuilder = new(64);
    private BpValue[] _cachedValues = [];
    private string? _lastParsedTemplate;
    private bool _hasVariables;
    private bool _forceRebuildResolved = true;

    public override string DisplayControlName { get; set; } = "Text Control";
    public override string Description { get; set; } = "A control that displays text (supports {dynamic.variables}).";
    public override BaseControl Create() => null!;

    public override URN Urn => _urnModule.ToUrnModule("rpgc").ToUrn("text_control");

    private bool _hasHeightBeenManuallyChanged;
    private bool _hasWidthBeenManuallyChanged;
    private bool _hasHUnitBeenManuallyChanged;
    private bool _hasWUnitBeenManuallyChanged;

    private bool _vAlignmentDirty = true;
    private bool _hAlignmentDirty = true;

    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// The evaluated text rendered on screen (with {variables} replaced by their live values).
    /// </summary>
    public string DisplayText { get; private set; } = string.Empty;

    public Color TextColor { get; set; } = Color.White;
    public IRpgFont? Font { get; set; }

    private ETextVAlignment _vAlignment = ETextVAlignment.Top;
    private ETextHAlignment _hAlignment = ETextHAlignment.Left;

    [ActivatorUtilitiesConstructor]
    public TextControl(IFontService fontService, IDynamicVariableRegistry? dynamicVariableRegistry = null)
    {
        _dynamicVariableRegistry = dynamicVariableRegistry;
        Visual = new TextVisual
        {
            Control = this
        };

        IRpgFont? font = null;
        fontService.GetFont("Arial").OnSuccess(_font => font = _font).OnFailure(_ =>
        {
            fontService.LoadFont(@"C:/Windows/Fonts/arial.ttf", "Arial");
            fontService.GetFont("Arial").OnSuccess(_font => font = _font).OnFailure(err =>
            {
                Logger.Error("Failed to load font: {0}", err);
            });
        });

        Font = font ?? throw new Exception("Failed to load font");
    }

    public TextControl(IFontService fontService, string text, IDynamicVariableRegistry? dynamicVariableRegistry = null)
        : this(fontService, dynamicVariableRegistry)
    {
        Text = text;
        DisplayText = text;
    }

    public TextControl(IFontService fontService, string text, Color textColor, IDynamicVariableRegistry? dynamicVariableRegistry = null)
        : this(fontService, text, dynamicVariableRegistry)
    {
        TextColor = textColor;
    }

    public EditableControlPropertyDescriptor<string> TextProperty { get; protected set; }
    public EditableControlPropertyDescriptor<Color> TextColorProperty { get; protected set; }
    public EditableControlPropertyDescriptor<ETextVAlignment> VerticalAlignmentProperty { get; protected set; }
    public EditableControlPropertyDescriptor<ETextHAlignment> HorizontalAlignmentProperty { get; protected set; }

    protected override void MakeExposedProperties()
    {
        base.MakeExposedProperties();

        TextProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<string>(
            "Text", () => Text, "Content".ToPipedPath(),
            "The text to display. Supports dynamic variables such as {player.name} or {player.movement.walk_speed}.",
            s =>
            {
                Text = s ?? string.Empty;
                _hAlignmentDirty = true;
                _vAlignmentDirty = true;
            },
            s => !string.IsNullOrEmpty(s)));

        TextColorProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<Color>(
            "Text color", () => TextColor, "Content".ToPipedPath(),
            "The color of the text.", c => TextColor = c));

        VerticalAlignmentProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<ETextVAlignment>(
            "Vertical alignment", () => _vAlignment, "Content".ToPipedPath(),
            "The vertical alignment of the text.", v => _vAlignment = v));

        HorizontalAlignmentProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<ETextHAlignment>(
            "Horizontal alignment", () => _hAlignment, "Content".ToPipedPath(),
            "The horizontal alignment of the text.", h => _hAlignment = h));

        SizeProperty.ValueChanged += (newValue, oldValue) =>
        {
            _vAlignmentDirty = true;
            _hAlignmentDirty = true;
            if (newValue is not Vector2 newSizeValue || oldValue is not Vector2 oldSizeValue)
                return;

            _hasHeightBeenManuallyChanged = Math.Abs(newSizeValue.Y - oldSizeValue.Y) > 0.001;
            _hasWidthBeenManuallyChanged = Math.Abs(newSizeValue.X - oldSizeValue.X) > 0.001;
            _hasHUnitBeenManuallyChanged = Visual.HeightUnit != ESizeUnitType.Pixels;
            _hasWUnitBeenManuallyChanged = Visual.WidthUnit != ESizeUnitType.Pixels;
        };

        SizeXUnitProperty.ValueChanged += (newValue, _) =>
        {
            _hAlignmentDirty = true;
            if (newValue is ESizeUnitType newUnit)
                _hasWUnitBeenManuallyChanged = newUnit != ESizeUnitType.Pixels;
        };

        SizeYUnitProperty.ValueChanged += (newValue, _) =>
        {
            _vAlignmentDirty = true;
            if (newValue is ESizeUnitType newUnit)
                _hasHUnitBeenManuallyChanged = newUnit != ESizeUnitType.Pixels;
        };

        VerticalAlignmentProperty.ValueChanged += (_, _) => _vAlignmentDirty = true;
        HorizontalAlignmentProperty.ValueChanged += (_, _) => _hAlignmentDirty = true;
    }

    public override void OnUpdate(in double elapsedTime)
    {
        if (!ReferenceEquals(_lastParsedTemplate, Text))
        {
            ParseTemplateOnce(Text);
        }

        if (!_hasVariables || _dynamicVariableRegistry == null)
        {
            DisplayText = Text;
            return;
        }

        // Check if any referenced dynamic variable changed value since last frame
        bool anyValueChanged = _forceRebuildResolved;
        int varIndex = 0;

        for (int i = 0; i < _segments.Count; i++)
        {
            var seg = _segments[i];
            if (!seg.IsVariable) continue;

            BpValue currentVal = _dynamicVariableRegistry.GetValue(
                seg.VariableKey,
                WidgetInstance?.OwnerEntity ?? default,
                WidgetInstance?.TargetEntity ?? default);
            if (currentVal != _cachedValues[varIndex])
            {
                _cachedValues[varIndex] = currentVal;
                anyValueChanged = true;
            }
            varIndex++;
        }

        if (!anyValueChanged)
            return;

        _forceRebuildResolved = false;
        _resolvedBuilder.Clear();
        varIndex = 0;

        for (int i = 0; i < _segments.Count; i++)
        {
            var seg = _segments[i];
            if (!seg.IsVariable)
            {
                _resolvedBuilder.Append(seg.Literal);
            }
            else
            {
                _resolvedBuilder.Append(_cachedValues[varIndex].ToString());
                varIndex++;
            }
        }

        DisplayText = _resolvedBuilder.ToString();
        _hAlignmentDirty = true;
        _vAlignmentDirty = true;
    }

    private void ParseTemplateOnce(string template)
    {
        _lastParsedTemplate = template;
        _segments.Clear();
        _hasVariables = false;
        _forceRebuildResolved = true;

        if (string.IsNullOrEmpty(template) || !template.Contains('{'))
        {
            DisplayText = template ?? string.Empty;
            return;
        }

        ReadOnlySpan<char> span = template.AsSpan();
        int cursor = 0;
        int varCount = 0;

        while (cursor < span.Length)
        {
            int openIdx = span[cursor..].IndexOf('{');
            if (openIdx < 0)
            {
                _segments.Add(new TemplateSegment(false, span[cursor..].ToString(), StringName.Empty));
                break;
            }

            openIdx += cursor;
            int closeIdx = span[(openIdx + 1)..].IndexOf('}');
            if (closeIdx < 0)
            {
                _segments.Add(new TemplateSegment(false, span[cursor..].ToString(), StringName.Empty));
                break;
            }

            closeIdx += openIdx + 1;

            if (openIdx > cursor)
            {
                _segments.Add(new TemplateSegment(false, span[cursor..openIdx].ToString(), StringName.Empty));
            }

            ReadOnlySpan<char> keySpan = span[(openIdx + 1)..closeIdx].Trim();
            if (!keySpan.IsEmpty)
            {
                // Zero-substring StringName creation directly from ReadOnlySpan<char>!
                var varKey = new StringName(keySpan);
                _segments.Add(new TemplateSegment(true, string.Empty, varKey));
                _hasVariables = true;
                varCount++;
            }

            cursor = closeIdx + 1;
        }

        if (_cachedValues.Length < varCount)
        {
            _cachedValues = new BpValue[varCount];
        }
    }

    public override void SyncVisual()
    {
        if (!IsPropertiesInitialized || Font == null)
            return;

        string activeText = string.IsNullOrEmpty(DisplayText) ? Text : DisplayText;
        var newSize = new Vector2(Visual.Width, Visual.Height);
        if (!_hasHUnitBeenManuallyChanged && !_hasHeightBeenManuallyChanged)
        {
            newSize.Y = (int)Math.Round(Font.MeasureString(activeText).Y);
        }
        if (!_hasWUnitBeenManuallyChanged && !_hasWidthBeenManuallyChanged)
        {
            newSize.X = (int)Math.Round(Font.MeasureString(activeText).X);
        }
        SizeProperty.Set(newSize);
        CalculateAlignment(activeText);
    }

    private void CalculateAlignment(string activeText)
    {
        var sizeValue = Visual.GlobalBounds;

        if (_hAlignmentDirty)
        {
            float newXOffset = _hAlignment switch
            {
                ETextHAlignment.Center => (sizeValue.Width - Font.MeasureString(activeText).X) / 2,
                ETextHAlignment.Right => sizeValue.Width - Font.MeasureString(activeText).X,
                _ => 0
            };
            ((TextVisual)Visual).TextOffset = new Vector2(newXOffset, ((TextVisual)Visual).TextOffset.Y);
            _hAlignmentDirty = false;
        }

        if (_vAlignmentDirty)
        {
            float newYOffset = _vAlignment switch
            {
                ETextVAlignment.Center => (sizeValue.Height - Font.MeasureString(activeText).Y) / 2,
                ETextVAlignment.Bottom => sizeValue.Height - Font.MeasureString(activeText).Y,
                _ => 0
            };
            ((TextVisual)Visual).TextOffset = new Vector2(((TextVisual)Visual).TextOffset.X, newYOffset);
            _vAlignmentDirty = false;
        }
    }
}