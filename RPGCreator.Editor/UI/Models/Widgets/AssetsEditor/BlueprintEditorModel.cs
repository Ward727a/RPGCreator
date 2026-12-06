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
using RPGCreator.SDK.Assets.Blueprints;
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.Editor.UI.Models.Widgets.AssetsEditor;

public enum BpInspectorTargetKind
{
    None = 0,
    Node = 1,
    Variable = 2
}

[EditorUiModel]
public class BlueprintEditorModel
{
    public BlueprintReference? BpReference = null;
    public BlueprintAssetDefinition? SharedAsset = null;
    public BlueprintGraphData? Graph = null;
    public bool IsDirty = false;

    public string NodeSearchQuery = string.Empty;
    public string PromoteAssetName = "NewSharedBlueprint";

    public BpInspectorTargetKind InspectorTarget = BpInspectorTargetKind.None;
    public int SelectedNodeId = -1;
    public Ulid SelectedVariableId = Ulid.Empty;

    /// <summary>
    /// Live INodeLogic instances mapped by their integer Node ID in the ImNodes graph.
    /// </summary>
    public Dictionary<int, INodeLogic> LiveNodes = new();

    /// <summary>
    /// Maps an ImNodes integer Pin ID to its live (NodeId, IsInput, ConnectorIndex, IConnectorLogic).
    /// </summary>
    public Dictionary<int, (int NodeId, bool IsInput, int PinIndex, IConnectorLogic Connector)> PinLookup = new();

    public HashSet<int> InitializedNodePositions = [];
}