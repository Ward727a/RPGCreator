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

using RPGCreator.SDK.Common.Attributes;
using RPGCreator.SDK.ECS.Components;
using RPGCreator.SDK.GameUI.Core;
using RPGCreator.SDK.GameUI.Events.Contexts;

namespace RPGCreator.SDK.GameUI.Events.Actions;

public enum ActorWidgetVisibilityChangeMode : byte
{
    Show = 0,
    Hide = 1,
    Toggle = 2
}

[GuiActionMeta(
    "rpgc://gui/actions/set_actor_widget_visibility",
    "Show / Hide Actor UI Slot",
    "Shows, hides, or toggles a UI Widget slot attached to this Actor.",
    supportedContexts: typeof(EntityTriggerEventContext))]
public partial class SetActorWidgetVisibilityAction : IGuiAction
{
    public string Name => "Show / Hide Actor UI Slot";
    public string Description => "Shows, hides, or toggles a UI Widget slot attached to this Actor.";
    public Type[] SupportedEventContexts { get; } = [typeof(EntityTriggerEventContext)];

    [GuiControlProperty(DisplayName = "Slot Name", Description = "Name of the Actor UI Widget slot (e.g. 'DefaultUI', 'Dialogue', 'Shop').")]
    private string _slotName = "DefaultUI";

    [GuiControlProperty(DisplayName = "Mode", Description = "Whether to Show, Hide, or Toggle the UI slot.")]
    private ActorWidgetVisibilityChangeMode _mode = ActorWidgetVisibilityChangeMode.Toggle;

    public void Execute(GuiEventContext context)
    {
        if (context is not EntityTriggerEventContext trigCtx)
            return;

        if (!trigCtx.World.IsAlive(trigCtx.SelfEntity) || !trigCtx.World.Has<ActorWidgetComponent>(trigCtx.SelfEntity))
            return;

        ref var widgetComp = ref trigCtx.World.Get<ActorWidgetComponent>(trigCtx.SelfEntity);
        if (widgetComp.Slots == null)
            return;

        foreach (var slot in widgetComp.Slots)
        {
            if (string.Equals(slot.SlotName, _slotName, StringComparison.OrdinalIgnoreCase))
            {
                slot.RuntimeIsVisible = _mode switch
                {
                    ActorWidgetVisibilityChangeMode.Show => true,
                    ActorWidgetVisibilityChangeMode.Hide => false,
                    _ => !slot.RuntimeIsVisible
                };

                // Propagate TargetEntity (the player who triggered the zone) to spawned controls if any
                slot.RuntimeInstance?.TargetEntity = trigCtx.OtherEntity;
            }
        }
    }

    public bool Match(GuiEventContext context) => context is EntityTriggerEventContext;
}
