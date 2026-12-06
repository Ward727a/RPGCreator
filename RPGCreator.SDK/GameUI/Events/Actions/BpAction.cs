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

using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Common.Attributes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.GameUI.Core;
using RPGCreator.SDK.GameUI.Events.Contexts;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Services.Assets;

namespace RPGCreator.SDK.GameUI.Events.Actions;

[GuiActionMeta("rpgc://gui/actions/bp_action", "Blueprint Action", "Executes an embedded or shared Blueprint graph when triggered.", supportedContexts: typeof(GuiEventContext))]
public partial class BpAction(IAssetManager assetManager, IBlueprintRegistry blueprintRegistry) : IGuiAction
{
    public string Name => "Blueprint Action";
    public string Description => "Executes an embedded or shared Blueprint graph when triggered.";
    public Type[] SupportedEventContexts { get; } = [typeof(GuiEventContext)];

    [GuiControlProperty(DisplayName = "Blueprint", Description = "The embedded or shared blueprint executed by this action.")]
    private BlueprintReference _blueprint = new();

    public void Execute(GuiEventContext context)
    {
        var graph = _blueprint.ResolveGraph(assetManager);
        if (graph != null)
        {
            Logger.Debug("Executing Bp Action with GraphId: {gId}", args: [graph.GraphId]);
            
            var compiledContextArg = new CompiledBpContextArgs(1);
            compiledContextArg.SetArgument(0, new BpValue(){ObjectValue = context.Sender});
            
            blueprintRegistry.ExecuteBlueprint(graph.GraphId, new CompiledBpContext(compiledContextArg)).OnFailure((
                err) =>
            {
                Logger.Error("Failed to execute Blueprint Graph for Bp Action: {err}", args: [err]);
            });
        }
        else
        {
            Logger.Error("Failed to resolve Blueprint Graph for Bp Action");
        }
    }

    public bool Match(GuiEventContext context) => true;
}