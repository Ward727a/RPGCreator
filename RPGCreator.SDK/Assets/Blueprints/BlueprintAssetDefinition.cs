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

using RPGCreator.SDK.Services.Assets;
using RPGCreator.Shared.Attributes;

namespace RPGCreator.SDK.Assets.Blueprints;

[TypeDiscriminator("rpgc", "sdk", "definitions", "blueprint")]
[AssetType("blueprints", "rbp")]
public class BlueprintAssetDefinition : IAssetDto
{
    public Ulid AssetId { get; init; } = Ulid.NewUlid();
    public List<Ulid> Dependencies { get; init; } = [];

    public string Name { get; set; } = "New Blueprint";
    public string Description { get; set; } = string.Empty;

    public BlueprintGraphData Graph { get; set; } = BlueprintGraphData.CreateWithStartNode();
}