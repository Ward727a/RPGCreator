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
using RPGCreator.SDK.Blueprints;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Assets.Blueprints;

public enum BlueprintStorageMode : byte
{
    /// <summary>
    /// Stored directly inside the owning object (e.g. button event, map actor instance).
    /// </summary>
    Embedded = 0,

    /// <summary>
    /// References a shared BlueprintAssetDefinition (.rbp) in the AssetManager.
    /// </summary>
    SharedAsset = 1
}

public class BlueprintNodeDto
{
    public int Id { get; set; }
    public URN NodeTypeUrn { get; set; } = URN.Empty;
    public string Title { get; set; } = "Node";
    public Vector2 EditorPosition { get; set; } = new(100, 100);
    public Dictionary<string, string> Properties { get; set; } = [];
}

public record struct BlueprintLinkDto(
    int LinkId,
    int OutputPinId,
    int InputPinId
);

public class BlueprintGraphData
{
    public Ulid GraphId { get; init; } = Ulid.NewUlid();
    public int NextIdCounter { get; set; } = 10;
    public List<BlueprintNodeDto> Nodes { get; set; } = [];
    public List<BlueprintLinkDto> Links { get; set; } = [];
    public List<BlueprintParameters> Parameters { get; set; } = [];

    public static BlueprintGraphData CreateWithStartNode()
    {
        var graph = new BlueprintGraphData();
        graph.Nodes.Add(new BlueprintNodeDto
        {
            Id = 1,
            NodeTypeUrn = new URN("rpgc", "bp_nodes", "start"),
            Title = "On Trigger / Start",
            EditorPosition = new Vector2(60, 120)
        });
        return graph;
    }
}

/// <summary>
/// Can hold either an inline <see cref="BlueprintGraphData"/> (Embedded)
/// OR an AssetId pointing to a shared <see cref="BlueprintAssetDefinition"/> (.rbp).
/// </summary>
[EngineType("rpgc","sdk","common/blueprint_ref")]
public class BlueprintReference
{
    public BlueprintStorageMode Mode { get; set; } = BlueprintStorageMode.Embedded;

    [AssetReference]
    public Ulid SharedAssetId { get; set; } = Ulid.Empty;

    public BlueprintGraphData? EmbeddedGraph { get; set; } = BlueprintGraphData.CreateWithStartNode();

    public BlueprintGraphData? ResolveGraph(IAssetManager assetManager)
    {
        if (Mode == BlueprintStorageMode.Embedded)
        {
            EmbeddedGraph ??= BlueprintGraphData.CreateWithStartNode();
            return EmbeddedGraph;
        }

        if (SharedAssetId != Ulid.Empty)
        {
            var res = assetManager.GetAsset<BlueprintAssetDefinition>(SharedAssetId);
            if (res.IsSuccess)
                return res.Value.Graph;
        }

        return null;
    }
}
