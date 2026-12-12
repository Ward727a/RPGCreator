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

using RPGCreator.SDK.GameUI.Visual;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.GameUI.Controls;

[EngineType("rpgc", "gameUi_control", "panel_control")]
public class PanelControl : BaseControl
{
    public override URN Urn => _urnModule.ToUrnModule("rpgc").ToUrn("panel_control");

    public override string DisplayControlName { get; set; } = "Panel Control";
    public override string Description { get; set; } = "A panel control for grouping other controls.";
    
    public EditableControlPropertyDescriptor<float> CornerRadiusProperty { get; private set; }
    public EditableControlPropertyDescriptor<float> BorderThicknessProperty { get; private set; }
    public EditableControlPropertyDescriptor<Color> BorderColorProperty { get; private set; }
    public EditableControlPropertyDescriptor<Color> BackgroundColorProperty { get; private set; }

    public override BaseControl Create() => null!;

    public PanelControl()
    {
        Visual = new PanelVisual();
        Visual.Width = 100;
        Visual.Height = 100;
    }
    
    public override void OnUpdate(in double elapsedTime)
    {
        return;
    }

    public override void SyncVisual()
    {
        return;
    }

    protected override void MakeExposedProperties()
    {
        base.MakeExposedProperties();
        
        var panelVisual = (PanelVisual)Visual;
        
        CornerRadiusProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<float>("Corner radius", () => panelVisual.CornerRadius, "Appearance".ToPipedPath(),
            "The corner radius of the button.", f => panelVisual.CornerRadius = f, validate: f => f >= 0));
        BorderThicknessProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<float>("Border thickness", () => panelVisual.BorderThickness, "Appearance".ToPipedPath(),
            "The thickness of the button's border.", f => panelVisual.BorderThickness = f, validate: f => f >= 0));
        BorderColorProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<Color>("Border color", () => panelVisual.BorderColor, "Appearance".ToPipedPath(),
            "The color of the button's border.", c => panelVisual.BorderColor = c));
        BackgroundColorProperty = RegisterPropertyDescriptor(new EditableControlPropertyDescriptor<Color>("Background color", () => panelVisual.BackgroundColor, "Appearance".ToPipedPath(),
            "The color of the button's background.", c => panelVisual.BackgroundColor = c));
        
    }
    
}