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
using Hexa.NET.ImGui;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.SDK.Modules.Editor.Ui;

namespace RPGCreator.Editor.UI.Views.Widgets.Misc;

public class NoteTake(IEditorViewContext context, EditorViewDefinition definition) : SimpleEditorUiWindow(context, definition)
{
    private const string NOTE_TEXT_STORE_KEY = "NoteTake";
    private string _noteText = "";
    
    public override void OnOpened()
    {
        _noteText = Store.GetOrDefault(NOTE_TEXT_STORE_KEY, "");
    }

    public override void OnClosed()
    {
        Store.AddOrEdit(NOTE_TEXT_STORE_KEY, _noteText);
        ImNotify.Show("Note saved", "Note Saved", NotifyType.Success);
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        ImGui.SetNextWindowSize(new Vector2(400, 300), ImGuiCond.FirstUseEver);
        if(ImGui.Begin("Note Taking", ref IsOpenInternal))
        {
            if(ImGui.Button("Save"))
            {
                Store.AddOrEdit(NOTE_TEXT_STORE_KEY, _noteText);
                ImNotify.Show("Note saved", "Note Saved", NotifyType.Success);
            }
            ImGui.SameLine();
            if (ImGui.Button("Clear", ImGuiExt.ButtonType.Error))
            {
                ImModal.Show("Are you sure you want to clear the note?", () =>
                {
                    ImGui.TextWrapped("Are you sure you want to clear the note?");
                    if(ImGui.Button("Yes, clear it", ImGuiExt.ButtonType.Error))
                    {
                        _noteText = "";
                        Store.AddOrEdit(NOTE_TEXT_STORE_KEY, _noteText);
                        ImModal.CloseCurrent();
                    }
                    ImGui.SameLine();
                    if (ImGui.Button("Cancel"))
                    {
                        ImModal.CloseCurrent();
                    }
                });
            }
            ImGui.Text("Limit: 32,768 /");
            ImGui.SameLine(0f);
            ImGui.Text(_noteText.Length.ToString());
            ImGui.SeparatorText("Note Text");
            ImGui.InputTextMultiline("##NoteText", ref _noteText, 32_768, new Vector2(-1, -1));
        }
        ImGui.End();
    }
}