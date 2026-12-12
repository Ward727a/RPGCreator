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

using Hexa.NET.ImGui;
using RPGCreator.SDK;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.Settings.Engine;

public class EngineAbout(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUi(context, definition)
{
    private ProjectSettingsWindow.SettingsWrapper? _settingsWrapper;

    public override void OnActivate(object? args)
    {
        if (args is ProjectSettingsWindow.SettingsWrapper settingsWrapper)
        {
            _settingsWrapper = settingsWrapper;
        }
        else
        {
            Logger.Once.Error("Invalid argument type for {0} activation.", ViewId);
        }
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        if (drawAs != EDrawAs.Content)
        {
            Logger.Once.Error("{0} need to be drawn as Content to work.", ViewId);
            return;
        }

        ImGui.Text($"Engine About (V{RpgEnv.Versions.EngineVersion.ToString()})");
        ImGui.Separator();
        ImGui.Text("RPG Creator is an open-source project engine distributed under the Apache License, Version 2.0.");
        ImGui.Separator();
        ImGui.Text("Contact:");
        ImGui.Text("=> Mail: Ward727a@gmail.com");
        ImGui.Text("   Please use this object: \"RPG Creator [YourObject]\"");
        ImGui.Text("=> Discord: ward727");
        ImGui.Text("For urgent inquiries, sending both an email and a message on Discord is highly recommended for a quicker response.");
    }
}