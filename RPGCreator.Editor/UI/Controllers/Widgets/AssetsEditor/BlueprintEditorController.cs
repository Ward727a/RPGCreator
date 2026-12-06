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
using System.IO;
using System.Linq;
using System.Numerics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;
using RPGCreator.SDK;
using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.AssetsPre;
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Blueprints.CompilerLogic;
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.Editor.UI.Controllers.Widgets.AssetsEditor;

[EditorUiController]
public class BlueprintEditorController(
    BlueprintEditorModel model,
    IBpNodeRegistry nodeRegistry,
    IAssetManager assetManager,
    IEngineConfig engineConfig,
    ITypesRegistry typesRegistry)
{
    public readonly BlueprintEditorModel Model = model;

    public IEnumerable<IGrouping<string, INodeLogic>> GetCategorizedNodes(string searchFilter)
    {
        return nodeRegistry.RegisteredNodes.Values
            .Where(n => n.Category != BaseNodeLogic.HiddenCategory && n.Category != BaseNodeLogic.SpecialCategory)
            .Where(n => string.IsNullOrWhiteSpace(searchFilter) ||
                        n.Title.Contains(searchFilter, System.StringComparison.OrdinalIgnoreCase) ||
                        n.Category.ToString().Contains(searchFilter, System.StringComparison.OrdinalIgnoreCase))
            .GroupBy(n => n.Category.ToString());
    }

    public void Setup(object? args)
    {
        Clear();

        if (args is BlueprintReference bpRef)
        {
            Model.BpReference = bpRef;
            if (bpRef.Mode == BlueprintStorageMode.SharedAsset && bpRef.SharedAssetId != Ulid.Empty)
            {
                assetManager.GetAsset<BlueprintAssetDefinition>(bpRef.SharedAssetId).OnSuccess(asset =>
                {
                    Model.SharedAsset = asset;
                    Model.Graph = asset.Graph;
                });
            }
            else
            {
                bpRef.EmbeddedGraph ??= BlueprintGraphData.CreateWithStartNode();
                Model.Graph = bpRef.EmbeddedGraph;
            }
        }
        else if (args is BlueprintAssetDefinition assetDef)
        {
            Model.SharedAsset = assetDef;
            Model.Graph = assetDef.Graph;
        }

        RebuildLiveNodesFromDto();
    }

    /// <summary>
    /// Instantiates real <see cref="INodeLogic"/> objects from <see cref="IBpNodeRegistry"/> for each node in the graph DTO.
    /// </summary>
    private void RebuildLiveNodesFromDto()
    {
        Model.LiveNodes.Clear();
        Model.PinLookup.Clear();

        if (Model.Graph == null) return;

        foreach (var nodeDto in Model.Graph.Nodes)
        {
            var logic = nodeRegistry.CreateNodeInstance(nodeDto.NodeTypeUrn);
            if (logic == null) continue;

            for (int i = 0; i < logic.Inputs.Count; i++)
            {
                var input = logic.Inputs[i];
                if (nodeDto.Properties.TryGetValue(input.Title, out var savedStr))
                {
                    input.SendValue(savedStr);
                }
            }

            RegisterNodePins(nodeDto.Id, logic);
            Model.LiveNodes[nodeDto.Id] = logic;
        }
    }

    private void RegisterNodePins(int nodeId, INodeLogic logic)
    {
        for (int i = 0; i < logic.Inputs.Count; i++)
        {
            int pinId = GetPinId(nodeId, isInput: true, i);
            Model.PinLookup[pinId] = (nodeId, true, i, logic.Inputs[i]);
        }

        for (int i = 0; i < logic.Outputs.Count; i++)
        {
            int pinId = GetPinId(nodeId, isInput: false, i);
            Model.PinLookup[pinId] = (nodeId, false, i, logic.Outputs[i]);
        }
    }

    public static int GetPinId(int nodeId, bool isInput, int pinIndex)
        => nodeId * 1000 + (isInput ? 100 : 200) + pinIndex;

    public void AddNode(URN nodeUrn, Vector2 canvasPos)
    {
        if (Model.Graph == null) return;

        var logic = nodeRegistry.CreateNodeInstance(nodeUrn);
        if (logic == null) return;

        int nodeId = Model.Graph.NextIdCounter++;
        var dto = new BlueprintNodeDto
        {
            Id = nodeId,
            NodeTypeUrn = nodeUrn,
            Title = logic.Title,
            EditorPosition = canvasPos
        };

        Model.Graph.Nodes.Add(dto);
        RegisterNodePins(nodeId, logic);
        Model.LiveNodes[nodeId] = logic;
        Model.IsDirty = true;
    }

    public void TryCreateLink(int startPinId, int endPinId)
    {
        if (Model.Graph == null) return;
        if (!Model.PinLookup.TryGetValue(startPinId, out var startPin) ||
            !Model.PinLookup.TryGetValue(endPinId, out var endPin))
            return;

        // Ensure one is Output and the other is Input
        var outputPin = !startPin.IsInput ? startPin : endPin;
        var inputPin = startPin.IsInput ? startPin : endPin;
        int outId = !startPin.IsInput ? startPinId : endPinId;
        int inId = startPin.IsInput ? startPinId : endPinId;

        if (outputPin.IsInput == inputPin.IsInput || outputPin.NodeId == inputPin.NodeId)
            return;

        Type outType = outputPin.Connector.ValueType;
        Type inType = inputPin.Connector.ValueType;

        if (!inType.IsAssignableFrom(outType))
        {
            ImNotify.Show(
                "Incompatible Pins",
                $"Cannot connect '{outType.Name}' to '{inType.Name}'.",
                NotifyType.Warning,
                2.5f);
            return;
        }

        // Input pins only allow 1 incoming connection
        Model.Graph.Links.RemoveAll(l => l.InputPinId == inId);

        int linkId = Model.Graph.NextIdCounter++;
        Model.Graph.Links.Add(new BlueprintLinkDto(linkId, outId, inId));
        Model.IsDirty = true;
    }

    public void RemoveLink(int linkId)
    {
        if (Model.Graph == null) return;
        if (Model.Graph.Links.RemoveAll(l => l.LinkId == linkId) > 0)
            Model.IsDirty = true;
    }

    public bool IsInputPinConnected(int pinId)
        => Model.Graph != null && Model.Graph.Links.Any(l => l.InputPinId == pinId);

    public void SyncConnectorValuesToDto()
    {
        if (Model.Graph == null) return;

        foreach (var nodeDto in Model.Graph.Nodes)
        {
            if (!Model.LiveNodes.TryGetValue(nodeDto.Id, out var logic))
                continue;

            foreach (var input in logic.Inputs)
            {
                if (input is ExecConnectorLogic) continue;
                nodeDto.Properties[input.Title] = input.GetRawValue()?.ToString() ?? string.Empty;
            }
        }
    }
    
    public void CompileToCs()
    {
        var compilerDataResult = BlueprintCompilerData.FromGraph(Model.Graph!, nodeRegistry);
        if (compilerDataResult.IsSuccess)
        {
            var csharpResult = new CodeCompiler(engineConfig, typesRegistry).CompileToCSharp(compilerDataResult.Value);
                
            if (csharpResult.IsSuccess)
            {
                string cacheDir = Path.Combine(RpgEnv.PathFormat.GetCacheFolder(), "Blueprints");
                Directory.CreateDirectory(cacheDir);
                File.WriteAllText(Path.Combine(cacheDir, $"bp_{Model.Graph.GraphId}.cs"), csharpResult.Value);
                Logger.Debug($"Blueprint '{Model.Graph.GraphId}' compiled to C# successfully to '{Path.Combine(cacheDir, $"bp_{Model.Graph.GraphId}.cs")}'.");
            }
        }
    }

    public void SaveSharedAsset()
    {
        SyncConnectorValuesToDto();
        if (Model.SharedAsset != null)
        {
            assetManager.SaveAsset(Model.SharedAsset);
            Model.IsDirty = false;
            ImNotify.Show("Saved!", $"Blueprint '{Model.SharedAsset.Name}' saved.", NotifyType.Success, 2f);
        }
    }

    public void PromoteToSharedAsset(string name)
    {
        if (Model.Graph == null || Model.BpReference == null || string.IsNullOrWhiteSpace(name))
            return;

        SyncConnectorValuesToDto();

        var newAsset = new BlueprintAssetDefinition
        {
            Name = name.Trim(),
            Graph = Model.Graph
        };

        assetManager.SaveAsset(newAsset);
        Model.BpReference.Mode = BlueprintStorageMode.SharedAsset;
        Model.BpReference.SharedAssetId = newAsset.AssetId;
        Model.SharedAsset = newAsset;
        Model.IsDirty = false;
        ImNotify.Show("Promoted!", $"Created shared Blueprint '{newAsset.Name}'.", NotifyType.Success, 3f);
    }

    public void Clear()
    {
        SyncConnectorValuesToDto();
        Model.LiveNodes.Clear();
        Model.PinLookup.Clear();
        Model.InitializedNodePositions.Clear();
        Model.BpReference = null;
        Model.SharedAsset = null;
        Model.Graph = null;
        Model.IsDirty = false;
    }
    
    public static readonly (string DisplayName, URN TypeUrn, object DefaultVal)[] SupportedVariableTypes =
    [
        ("String", new URN("rpgc://sdk/common/string"), ""),
        ("Int", new URN("rpgc://sdk/common/int"), 0),
        ("Float", new URN("rpgc://sdk/common/float"), 0f),
        ("Bool", new URN("rpgc://sdk/common/bool"), false)
    ];

    public ITypesRegistry TypesRegistry => typesRegistry;

    public void AddVariable()
    {
        if (Model.Graph == null) return;

        var newParam = new BlueprintParameters(
            Id: Ulid.NewUlid(),
            Name: $"NewVar_{Model.Graph.Parameters.Count + 1}",
            TypeUrn: SupportedVariableTypes[0].TypeUrn)
        {
            DefaultValue = SupportedVariableTypes[0].DefaultVal,
            IsExposed = true
        };

        Model.Graph.Parameters.Add(newParam);
        Model.InspectorTarget = BpInspectorTargetKind.Variable;
        Model.SelectedVariableId = newParam.Id;
        Model.IsDirty = true;
    }

    public void RemoveVariable(Ulid varId)
    {
        if (Model.Graph == null) return;
        if (Model.Graph.Parameters.RemoveAll(p => p.Id == varId && !p.BySystem) > 0)
        {
            if (Model.SelectedVariableId == varId)
            {
                Model.SelectedVariableId = Ulid.Empty;
                Model.InspectorTarget = BpInspectorTargetKind.None;
            }
            Model.IsDirty = true;
        }
    }

    public void DeleteNode(int nodeId)
    {
        if (Model.Graph == null) return;

        // Do not allow deleting the Start node (Id == 1)
        var dto = Model.Graph.Nodes.FirstOrDefault(n => n.Id == nodeId);
        if (dto == null || nodeId == 1)
            return;

        Model.Graph.Nodes.Remove(dto);
        Model.LiveNodes.Remove(nodeId);

        // Remove all pins and links attached to this node
        var pinIdsToRemove = Model.PinLookup
            .Where(kv => kv.Value.NodeId == nodeId)
            .Select(kv => kv.Key)
            .ToHashSet();

        foreach (var pid in pinIdsToRemove)
            Model.PinLookup.Remove(pid);

        Model.Graph.Links.RemoveAll(l => pinIdsToRemove.Contains(l.OutputPinId) || pinIdsToRemove.Contains(l.InputPinId));

        if (Model.SelectedNodeId == nodeId)
        {
            Model.SelectedNodeId = -1;
            Model.InspectorTarget = BpInspectorTargetKind.None;
        }

        Model.IsDirty = true;
    }

    /// <summary>
    /// Saves & compiles the blueprint. Returns true if the window should close (for Embedded blueprints).
    /// </summary>
    public bool SaveAndCompile()
    {
        SyncConnectorValuesToDto();
        CompileToCs();

        if (Model.SharedAsset != null)
        {
            assetManager.SaveAsset(Model.SharedAsset);
            Model.IsDirty = false;
            ImNotify.Show("Blueprint Saved!", $"Shared Blueprint '{Model.SharedAsset.Name}' (.rbp) saved and compiled.", NotifyType.Success, 2.5f);
            return false;
        }

        Model.IsDirty = false;
        ImNotify.Show(
            "Embedded Blueprint Saved!",
            "Blueprint compiled and stored directly inside its owner (it will not appear as a separate file in the Assets Explorer).",
            NotifyType.Success,
            3.5f);
        return true;
    }

}