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

using Arch.Core;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.GameUI.Core;
using RPGCreator.SDK.GameUI.Events.Contexts;
using RPGCreator.SDK.GameUI.Interfaces;

namespace RPGCreator.SDK.GameUI.Events.Actions;

[GuiActionMeta(
    "rpgc://gui/actions/close_current_widget",
    "Close Current Widget",
    "Closes or hides the UI Widget that contains the control triggering this action.",
    supportedContexts: typeof(GuiEventContext))]
public class CloseCurrentWidgetAction(IUiManager uiManager) : IGuiAction
{
    public string Name => "Close Current Widget";
    public string Description => "Closes or hides the UI Widget that contains the control triggering this action.";
    public Type[] SupportedEventContexts { get; } = [typeof(GuiEventContext)];

    public void Execute(GuiEventContext context)
    {
        if (context.Sender.WidgetInstance is { } widgetInstance)
        {
            uiManager.CloseWidget(widgetInstance);
        }
    }

    public bool Match(GuiEventContext context)
    {
        return context.Sender.WidgetInstance != null;
    }
}