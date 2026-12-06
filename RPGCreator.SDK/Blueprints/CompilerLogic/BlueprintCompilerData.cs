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
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Blueprints.CompilerLogic;

public readonly record struct BlueprintCompilerData()
{
    public Ulid Id { get; init; }
    public INodeLogic StartNode { get; init; }
    public List<INodeLogic> Nodes { get; init; } = new();
    public List<ConnectionLogic> Connections { get; init; } = new();
    public List<BlueprintParameters> Parameters { get; init; } = new();
    public List<BlueprintParameters> Arguments { get; init; } = new();
    public static Result<BlueprintCompilerData> FromGraph(BlueprintGraphData graph, IBpNodeRegistry nodeRegistry)
    {
        var nodesByIntId = new Dictionary<int, INodeLogic>();
        var pinLookup = new Dictionary<int, (INodeLogic Node, bool IsInput, IConnectorLogic Connector)>();
        INodeLogic? startNode = null;

        var startUrn = "bp_nodes".ToUrnSingleModule().ToUrnModule("rpgc").ToUrn("start");

        foreach (var nodeDto in graph.Nodes)
        {
            var logic = nodeRegistry.CreateNodeInstance(nodeDto.NodeTypeUrn);
            if (logic == null)
                continue;

            foreach (var input in logic.Inputs)
            {
                if (nodeDto.Properties.TryGetValue(input.Title, out var rawVal))
                {
                    ApplyRawValue(input, rawVal);
                }
            }

            for (int i = 0; i < logic.Inputs.Count; i++)
            {
                int pinId = nodeDto.Id * 1000 + 100 + i;
                pinLookup[pinId] = (logic, true, logic.Inputs[i]);
            }

            for (int i = 0; i < logic.Outputs.Count; i++)
            {
                int pinId = nodeDto.Id * 1000 + 200 + i;
                pinLookup[pinId] = (logic, false, logic.Outputs[i]);
            }

            if (startNode == null && logic.Urn == startUrn)
            {
                startNode = logic;
            }

            nodesByIntId[nodeDto.Id] = logic;
        }

        if (startNode == null)
            return Result<BlueprintCompilerData>.Fail("Blueprint graph does not contain a Start node.");

        var connections = new List<ConnectionLogic>();
        foreach (var link in graph.Links)
        {
            if (!pinLookup.TryGetValue(link.OutputPinId, out var outPin) ||
                !pinLookup.TryGetValue(link.InputPinId, out var inPin))
                continue;

            inPin.Connector.RuntimeParentConnector = outPin.Connector.RuntimeId;

            connections.Add(new ConnectionLogic(
                sourceConnectorId: outPin.Connector.RuntimeId,
                targetConnectorId: inPin.Connector.RuntimeId,
                sourceNodeId: outPin.Node.RuntimeId,
                targetNodeId: inPin.Node.RuntimeId
            ));
        }

        return Result<BlueprintCompilerData>.Ok(new BlueprintCompilerData
        {
            Id = graph.GraphId,
            StartNode = startNode,
            Nodes = nodesByIntId.Values.ToList(),
            Connections = connections,
            Parameters = graph.Parameters
        });
    }

    private static void ApplyRawValue(IConnectorLogic connector, string raw)
    {
        switch (connector)
        {
            case StringConnectorLogic strConn:
                strConn.Value = raw;
                break;
            case IntConnectorLogic intConn when int.TryParse(raw, out int iv):
                intConn.Value = iv;
                break;
            case FloatConnectorLogic floatConn when float.TryParse(raw, out float fv):
                floatConn.Value = fv;
                break;
            case BoolConnectorLogic boolConn when bool.TryParse(raw, out bool bv):
                boolConn.Value = bv;
                break;
        }
    }
}