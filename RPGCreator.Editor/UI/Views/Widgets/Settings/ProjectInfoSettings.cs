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
using Fluxor;
using Hexa.NET.ImGui;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.SDK.Assets.Map;
using RPGCreator.SDK.Assets.UI;
using RPGCreator.SDK.AssetsPre.MetaData;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Serializer;
using RPGCreator.SDK.Services.Assets;
using RPGCreator.SDK.States;

namespace RPGCreator.Editor.UI.Views.Widgets.Settings;

public class ProjectInfoSettings(
    IEditorViewContext context, 
    EditorViewDefinition definition,
    IState<ProjectState> projectState,
    IAssetManager assetManager,
    ISerializerService serializerService) : SimpleEditorUi(context, definition)
{

    private ProjectSettingsWindow.SettingsWrapper? _settingsWrapper;
    private ProjectMetaData? _projectMetaData;
    
    public override void OnActivate(object? args)
    {
        if (args is ProjectSettingsWindow.SettingsWrapper settingsWrapper)
        {
            _settingsWrapper = settingsWrapper;
            _projectMetaData = projectState.Value.ProjectMetaData;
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

        if (_settingsWrapper == null)
        {
            Logger.Once.Error("{0} is not activated with a valid SettingsWrapper.", ViewId);
            return;
        }
        
        if (_projectMetaData == null)
        {
         ImGui.TextDisabled("No project is currently loaded.");
         ImGui.End();
         return;
        }

        if (_settingsWrapper.NeedsSave && _settingsWrapper.IsDirty)
        {
            SaveProjectMeta(_projectMetaData);
        }

        float footerHeight = ImGui.CalcButtonSize("Save Settings").Y + ImGui.GetStyle().FramePadding.Y * 3f;
        ImGui.BeginChild("##ProjectSettingsScroll", new Vector2(0, -footerHeight));

        ImGui.SeparatorText("General Information");

        string name = _projectMetaData.Name;
        if (ImGui.InputText("Game Title", ref name, 256))
        {
            _projectMetaData.Name = name;
            _settingsWrapper.IsDirty = true;
        }

        string desc = _projectMetaData.Description;
        if (ImGui.InputTextMultiline("Description", ref desc, 512, new Vector2(-1, 60)))
        {
            _projectMetaData.Description = desc;
            _settingsWrapper.IsDirty = true;
        }

        string copyright = _projectMetaData.Copyright ?? string.Empty;
        if (ImGui.InputText("Copyright", ref copyright, 256))
        {
            _projectMetaData.Copyright = copyright;
            _settingsWrapper.IsDirty = true;
        }

        // --- 2. STARTUP & MAPS ---
        ImGui.SeparatorText("Startup & Maps");

        var maps = LoadAllAssets<MapDefinition>();
        var currentMainMap = maps.FirstOrDefault(m => m.AssetId == _projectMetaData.MainMapId);
        string mainMapLabel = currentMainMap != null ? currentMainMap.Name : "None (First Map in Project)";

        if (ImGui.BeginCombo("Starting Map (Main Map)", mainMapLabel))
        {
         if (ImGui.Selectable("None (Auto)", _projectMetaData.MainMapId == Ulid.Empty))
         {
             _projectMetaData.MainMapId = Ulid.Empty;
             _settingsWrapper.IsDirty = true;
         }

         foreach (var map in maps)
         {
             if (ImGui.Selectable($"{map.Name}##{map.AssetId}", map.AssetId == _projectMetaData.MainMapId))
             {
                 _projectMetaData.MainMapId = map.AssetId;
                 _settingsWrapper.IsDirty = true;
             }
         }
         ImGui.EndCombo();
        }
        ImGui.SetItemTooltip("The map loaded when starting a New Game.");

        // --- 3. GAME UI & MENUS ---
        ImGui.SeparatorText("Game UI & Default Menus");

        var uiWidgets = LoadAllAssets<UiWidgetDefinition>();

        _projectMetaData.MainMenuWidgetId = DrawUiWidgetSelector(
            "Main Menu (Title Screen)",
            _projectMetaData.MainMenuWidgetId,
            uiWidgets.Where(w => w.Kind == UiWidgetKind.MenuScreen),
            "Displayed when launching the game before entering the Starting Map.");

        _projectMetaData.DefaultHudWidgetId = DrawUiWidgetSelector(
            "Default In-Game HUD",
            _projectMetaData.DefaultHudWidgetId,
            uiWidgets.Where(w => w.Kind == UiWidgetKind.HudOverlay),
            "Automatically displayed as an overlay when a map is loaded.");

        _projectMetaData.PauseMenuWidgetId = DrawUiWidgetSelector(
            "Pause Menu",
            _projectMetaData.PauseMenuWidgetId,
            uiWidgets.Where(w => w.Kind == UiWidgetKind.MenuScreen),
            "Opened when the player presses the Pause key in-game.");

        ImGui.EndChild();
        
    }
    private Ulid DrawUiWidgetSelector(string label, Ulid currentId, IEnumerable<UiWidgetDefinition> candidates, string tooltip)
    {
        var list = candidates.ToList();
        var current = list.FirstOrDefault(w => w.AssetId == currentId);
        string preview = current != null ? current.Name : "None";

        if (ImGui.BeginCombo(label, preview))
        {
            if (ImGui.Selectable("None", currentId == Ulid.Empty))
            {
                currentId = Ulid.Empty;
                _settingsWrapper.IsDirty = true;
            }

            foreach (var widget in list)
            {
                if (ImGui.Selectable($"{widget.Name}##{widget.AssetId}", widget.AssetId == currentId))
                {
                    currentId = widget.AssetId;
                    _settingsWrapper.IsDirty = true;
                }
            }
            ImGui.EndCombo();
        }
        ImGui.SetItemTooltip(tooltip);

        return currentId;
    }

    private List<T> LoadAllAssets<T>() where T : class, IAssetDto
    {
        var list = new List<T>();
        foreach (var id in assetManager.ListAssets<T>())
        {
            assetManager.GetAsset<T>(id).OnSuccess(list.Add);
        }
        return list;
    }

    private void SaveProjectMeta(ProjectMetaData meta)
    {
        string path = !string.IsNullOrWhiteSpace(meta.JsonFilePath)
            ? meta.JsonFilePath
            : Path.Combine(projectState.Value.Directory, "project.config.json");

        var res = serializerService.SerializeTo(meta, path);
        if (res.IsFailure)
        {
            ImNotify.Show("Error!", res.Error, NotifyType.Error, 4f);
            return;
        }

        _settingsWrapper.IsDirty = false;
        _settingsWrapper.NeedsSave = false;
        ImNotify.Show("Saved!", "Project settings saved.", NotifyType.Success, 2f);
    }
}