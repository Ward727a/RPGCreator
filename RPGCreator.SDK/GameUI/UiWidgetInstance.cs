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
using Arch.Core;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.GameUI.Controls;
using RPGCreator.SDK.GameUI.Interfaces;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.GameUI;

public class UiWidgetInstance
{
    public Ulid InstanceId { get; } = Ulid.NewUlid();
    public UiWidgetDefinition Definition { get; }
    
    public Entity OwnerEntity { get; set; } = Entity.Null;
    public Entity TargetEntity { get; set; } = Entity.Null;
    
    public bool IsVisible { get; set; } = true;

    public Vector2 ScreenOffset
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            foreach (var control in RootControls)
                control.Visual.MarkDirty();
        }
    } = Vector2.Zero;

    public List<BaseControl> RootControls { get; } = [];

    public UiWidgetInstance(UiWidgetDefinition definition)
    {
        Definition = definition;
    }

    public void Draw(IUiRendererContext context)
    {
        if (!IsVisible)
            return;
        
        if (RootControls.Count <= 0)
            return;

        foreach (var rootControl in RootControls)
        {
            if(!rootControl.IsVisible)
                continue;

            rootControl.DrawControl(context);
        }
    }

    public void Update(double elapsedTime, Viewport viewport, Rect screenRect)
    {
        var instanceRect = new Rect(
            ScreenOffset.X,
            ScreenOffset.Y,
            viewport.Width,
            viewport.Height);
        
        foreach (var rootControl in RootControls)
        {
            rootControl.UpdateControl(elapsedTime, instanceRect, screenRect);
        }
    }

    public BaseControl? FindControlAt(Vector2 position)
    {
        if (!IsVisible)
            return null;

        for (int i = RootControls.Count - 1; i >= 0; i--)
        {
            var hit = RootControls[i].GetControlAt(position);
            if (hit != null)
                return hit;
        }

        return null;
    }
}