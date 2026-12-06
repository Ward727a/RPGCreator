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

using System.CodeDom.Compiler;
using RPGCreator.SDK.Blueprints.ConnectorLogics;
using RPGCreator.SDK.Blueprints.Logics;
using RPGCreator.Shared.Attributes;
using RPGCreator.Shared.Types;

namespace RPGCreator.SDK.Blueprints.Nodes;

[BpNode]
public sealed class PrintNodeLogic : BaseNodeLogic
{
    public override FlowType FlowType => FlowType.Linear;
    public override string Title => "Print Message";
    public override PipedPath Category => "Debug".ToPipedPath();
    public override URN Urn => DefaultUrnModule.ToUrnModule("rpgc").ToUrn("print");

    public PrintNodeLogic()
    {
        Inputs =
        [
            new ExecConnectorLogic("In"),
            new StringConnectorLogic("Message") { Value = "Hello RPG Creator!" }
        ];
        Outputs =
        [
            new ExecConnectorLogic("Out")
        ];
    }

    public override void GenerateCode(CodeContext context, IndentedTextWriter writer)
    {
        string msg = GetConnectorValue(context, Inputs[1]);
        writer.WriteLine($"RPGCreator.SDK.Common.Logging.Logger.Info(\"{msg}\");");
    }
}