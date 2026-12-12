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

using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.PipelineManager;
using RPGCreator.SDK.Projects;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.Map;

namespace RPGCreator.RuntimeLib.Pipelines.ProjectSteps;

[PipelineStep(typeof(LoadProjectStepContext))]
public class LoadProjectAssetsPipelineStep(IAssetManager assetManager, IMaterialRegistry materialRegistry) : IPipelineStep<LoadProjectStepContext>
{
    public IEnumerable<Type> RunAfter { get; } = [typeof(LoadProjectResourcesPipelineStep)];
    public IEnumerable<Type> RunBefore { get; } = [];
    public ValueTask RunAsync(LoadProjectStepContext context)
    {
        Logger.Debug("[LoadProjectAssetsPipelineStep] Loaded project assets");
        assetManager.RefreshAssets();
        Logger.Debug("[LoadProjectAssetsPipelineStep] Loaded project materials");
        materialRegistry.Load();
        return default;
    }
}