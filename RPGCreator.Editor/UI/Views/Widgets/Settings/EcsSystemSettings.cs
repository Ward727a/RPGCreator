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
using System.Linq;
using System.Numerics;
using Fluxor;
using Hexa.NET.ImGui;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.SDK.Attributes;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Registry;
using RPGCreator.SDK.Scenes;
using RPGCreator.SDK.Services.EngineService;
using RPGCreator.SDK.States;

namespace RPGCreator.Editor.UI.Views.Widgets.Settings;


public class EcsSystemSettings(
    IEditorViewContext context,
    EditorViewDefinition definition,
    IEcsSystemRegistry systemRegistry,
    IEngineConfig engineConfig,
    ISceneManager sceneManager,
    IState<ProjectState> projectState) : SimpleEditorUi(context, definition)
{
    private ProjectSettingsWindow.SettingsWrapper? _settingsWrapper;
    private string _searchQuery = string.Empty;
    private bool _lockCoreSystems = true;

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

        if (_settingsWrapper == null)
        {
            Logger.Once.Error("{0} is not activated with a valid SettingsWrapper.", ViewId);
            return;
        }

        if (!projectState.Value.HasProject)
        {
            ImGui.TextDisabled("No project is currently loaded.");
            return;
        }

        if (_settingsWrapper.NeedsSave)
        {
            if (_settingsWrapper.IsDirty)
            {
                systemRegistry.SaveInProjectConfig();
                _ = engineConfig.SaveProjectAsync();
                ApplySystemsToSimulation();
                _settingsWrapper.IsDirty = false;
                ImNotify.Show("Saved!", "ECS Systems settings saved.", NotifyType.Success, 2f);
            }
            _settingsWrapper.NeedsSave = false;
        }

        ImGui.SeparatorText("Game & Engine Systems (ECS)");

        ImGui.TextWrapped(
            "Systems are the active rules and behaviors that run your game at each frame (Player Movement, NPC AI, Triggers, Camera, Rendering). " +
            "You can disable optional gameplay systems if your project does not need them, or if an addon replaces them with custom behaviors.");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        var lockCheckboxWidth = 175f;
        var searchWidth = Math.Max(120f, ImGui.GetContentRegionAvail().X - lockCheckboxWidth - ImGui.GetStyle().ItemSpacing.X);

        ImGui.SetNextItemWidth(searchWidth);
        ImGui.InputTextWithHint("##EcsSystemSearch", "Search systems by name, category, or description...", ref _searchQuery, 128);

        ImGui.SameLine();
        ImGui.Checkbox("Lock Core Systems", ref _lockCoreSystems);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Prevents accidentally disabling essential engine systems (such as Camera or Tile rendering).\nUncheck this only if you are replacing a core system with a custom addon.");
        }

        var allSystems = systemRegistry.GetRegisteredEcsSystems();

        var disabledCoreSystems = allSystems
            .Where(s => s.attribute.IsCore && !systemRegistry.IsSystemEnabled(s.attribute.Urn))
            .ToList();

        if (disabledCoreSystems.Count > 0)
        {
            ImGui.Spacing();
            var names = string.Join(", ", disabledCoreSystems.Select(s => s.attribute.DisplayName));
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.65f, 0.2f, 1f));
            ImGui.TextWrapped($"Warning: {disabledCoreSystems.Count} Core System(s) currently disabled ({names}). " +
                              "Your game may not render or behave properly unless replaced by a custom system.");
            ImGui.PopStyleColor();
        }

        ImGui.Spacing();

        // Filter by search query
        var filteredSystems = allSystems
            .Where(s => MatchesSearch(s.attribute, _searchQuery))
            .ToList();

        DrawSystemsTable(filteredSystems);
    }

    private void DrawSystemsTable(List<(Type systemType, EcsSystemAttribute attribute)> systems)
    {
        const ImGuiTableFlags tableFlags =
            ImGuiTableFlags.Resizable |
            ImGuiTableFlags.Sortable |
            ImGuiTableFlags.BordersInnerH |
            ImGuiTableFlags.BordersOuter |
            ImGuiTableFlags.RowBg |
            ImGuiTableFlags.ScrollY;

        if (!ImGui.BeginTable("##EcsSystemsTable", 5, tableFlags, new Vector2(0, ImGui.GetContentRegionAvail().Y)))
            return;

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthFixed, 190f);
        ImGui.TableSetupColumn("Category", ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultSort, 120f);
        ImGui.TableSetupColumn("Description", ImGuiTableColumnFlags.WidthStretch | ImGuiTableColumnFlags.NoSort);
        ImGui.TableSetupColumn("Core", ImGuiTableColumnFlags.WidthFixed, 65f);
        ImGui.TableSetupColumn("Enabled", ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoSort, 85f);
        ImGui.TableHeadersRow();

        // Handle Column Sorting
        var sortSpecs = ImGui.TableGetSortSpecs();
        if (!sortSpecs.IsNull && sortSpecs.SpecsCount > 0)
        {
            var spec = sortSpecs.Specs[0];
            var ascending = spec.SortDirection == ImGuiSortDirection.Ascending;

            systems.Sort((a, b) =>
            {
                var cmp = spec.ColumnIndex switch
                {
                    0 => string.Compare(a.attribute.DisplayName, b.attribute.DisplayName, StringComparison.OrdinalIgnoreCase),
                    1 => string.Compare(a.attribute.Category, b.attribute.Category, StringComparison.OrdinalIgnoreCase),
                    3 => a.attribute.IsCore.CompareTo(b.attribute.IsCore),
                    _ => 0
                };
                if (cmp == 0)
                    cmp = string.Compare(a.attribute.DisplayName, b.attribute.DisplayName, StringComparison.OrdinalIgnoreCase);

                return ascending ? cmp : -cmp;
            });
            sortSpecs.SpecsDirty = false;
        }

        foreach (var (_, attr) in systems)
        {
            ImGui.PushID(attr.Urn.ToString());
            ImGui.TableNextRow();

            var isEnabled = systemRegistry.IsSystemEnabled(attr.Urn);

            ImGui.TableNextColumn();
            if (!isEnabled)
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.55f, 0.55f, 0.55f, 1f));
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(attr.DisplayName);
            if (!isEnabled)
                ImGui.PopStyleColor();

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"URN: {attr.Urn}\nPhase: {attr.Phase}");
            }

            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGui.TextDisabled(attr.Category);

            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGui.TextEllipsis(attr.Description);

            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            if (attr.IsCore)
            {
                ImGui.TextColored(new Vector4(0.4f, 0.8f, 1f, 1f), "Core");
            }
            else
            {
                ImGui.TextDisabled("Optional");
            }

            ImGui.TableNextColumn();
            var lockThisRow = attr.IsCore && _lockCoreSystems;
            if (lockThisRow)
                ImGui.BeginDisabled();

            if (ImGui.Checkbox("##Enabled", ref isEnabled))
            {
                systemRegistry.SetSystemEnabled(attr.Urn, isEnabled);
                _settingsWrapper!.IsDirty = true;
            }

            if (lockThisRow)
            {
                ImGui.EndDisabled();
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                {
                    ImGui.SetTooltip("This is a Core Engine System.\nUncheck 'Lock Core Systems' above if you really want to disable it.");
                }
            }

            if (!string.IsNullOrWhiteSpace(attr.DisableWarning))
            {
                ImGui.SameLine();
                var warnColor = isEnabled
                    ? new Vector4(0.75f, 0.65f, 0.3f, 0.75f)
                    : new Vector4(1f, 0.45f, 0.2f, 1f);

                ImGui.TextColored(warnColor, "(!)");
                ImGui.SetItemTooltip(attr.DisableWarning);
            }

            ImGui.PopID();
        }

        ImGui.EndTable();
    }

    private void ApplySystemsToSimulation()
    {
        sceneManager.Simulation.ClearSystems();
        foreach (var urn in systemRegistry.GetEnabledSystems())
        {
            systemRegistry.GetSystem(urn).OnSuccess(sys =>
            {
                sceneManager.Simulation.RegisterSystem(sys.systemType, sys.attribute.Phase);
            });
        }
        sceneManager.Simulation.ReloadSystems(sceneManager.Render);
    }

    private static bool MatchesSearch(EcsSystemAttribute attr, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        return attr.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               attr.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               attr.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               attr.Urn.ToString().Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}