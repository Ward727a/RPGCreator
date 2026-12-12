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

using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.PipelineManager;
using RPGCreator.SDK.Projects;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Scenes;

namespace RPGCreator.RuntimeLib.Pipelines.ProjectSteps;

[PipelineStep(typeof(LoadProjectStepContext))]
public class RegisterProjectEcsSystemsPipelineStep(ISceneManager sceneManager, IEcsSystemRegistry ecsSystemRegistry) : IPipelineStep<LoadProjectStepContext>
{
    public IEnumerable<Type> RunAfter { get; } = [typeof(LoadProjectConfigPipelineStep)];
    public IEnumerable<Type> RunBefore { get; } = [];
    public ValueTask RunAsync(LoadProjectStepContext context)
    {
        Logger.Debug("[RegisterProjectEcsSystemsPipelineStep] Registered project ECS systems");
        ecsSystemRegistry.LoadFromProjectConfig();
        
        foreach (var urn in ecsSystemRegistry.GetEnabledSystems())
        {
            ecsSystemRegistry.GetSystem(urn).OnSuccess((data) =>
            {
                var (systemType, meta) = data;
                sceneManager.Simulation.RegisterSystem(systemType, meta.Phase);
            }).OnFailure(err =>
            {
                Logger.Error($"[RegisterProjectEcsSystemsPipelineStep] Failed to register ECS system {urn}: {err}");
            });
        }
        
        
        return default;
    }
}