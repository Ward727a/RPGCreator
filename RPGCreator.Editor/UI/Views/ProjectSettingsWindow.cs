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
using RPGCreator.Shared.Types;
using ImGuiExt = RPGCreator.Editor.ImGuiLib.ImGuiExt;

namespace RPGCreator.Editor.UI.Views;

public class ProjectSettingsWindow(
    IEditorViewContext context,
    EditorViewDefinition definition,
    IState<ProjectState> projectState,
    IAssetManager assetManager,
    ISerializerService serializerService)
    : SimpleEditorUiWindow(context, definition)
{

    public class SettingsWrapper
    {
        public bool IsDirty { get; set; }
        public bool NeedsSave { get; set; }
    }

    private class SettingSection(URN viewId, string uniqueName, string displayName, string parentUniqueName, int wantedPosition)
    {
        public URN ViewId { get; } = viewId;
        public string UniqueName { get; } = uniqueName;
        public string DisplayName { get; } = displayName;
        public string ParentUniqueName { get; } = parentUniqueName;
        public int WantedPosition { get; } = wantedPosition < 0 ? int.MaxValue : wantedPosition;
        public List<SettingSection> Children { get; } = [];
    }
    
    private bool IsDirty => _settingsWrapper.IsDirty;
    private bool _shouldRebuildTree;

    private readonly StringName _settingsBinds = new("SettingSection");
    
    private readonly Dictionary<string, SettingSection> _settingSections = new();
    private readonly List<SettingSection> _rootSections = [];
    
    private readonly SettingsWrapper _settingsWrapper = new();
    private SettingSection? _selectedSection;
    
    private IEditorUiBindableView? _settingsView;

    protected override void OnChildBound(BoundChild child, StringName bindId)
    {
        if (bindId == _settingsBinds)
        {
            child.Payload.TryGet("UniqueName", out string? uniqueName);
            child.Payload.TryGet("DisplayName", out string? displayName);
            child.Payload.TryGet("ParentUniqueName", out string? parentUniqueName);
            child.Payload.TryGet("WantedPosition", out int? wantedPosition);
            
            var isValid = !string.IsNullOrEmpty(uniqueName) && !string.IsNullOrEmpty(displayName);
            if (!isValid)
            {
                Logger.Error("Invalid settings bind for child {0} for bind {1} in view {2}", child.ViewId, bindId, ViewId);
                return;
            }
            
            AddSettingSection(child.ViewId, uniqueName!, displayName!, parentUniqueName, wantedPosition);
            _shouldRebuildTree = true;
        }

        return;

        void AddSettingSection(URN viewId, string uniqueName, string displayName, string? parentUniqueName, int? wantedPosition)
        {
            var section = new SettingSection(viewId, uniqueName, displayName, parentUniqueName ?? string.Empty, wantedPosition ?? -1);

            if (!_settingSections.TryAdd(uniqueName, section))
            {
                Logger.Error("Duplicate setting section unique name {0} for view {1} is the same as view {2}", uniqueName, viewId, _settingSections[uniqueName].ViewId);
            }
        }
    }
    
    private void RebuildTreeIfNeeded()
    {
        if (!_shouldRebuildTree)
            return;

        _shouldRebuildTree = false;
        _rootSections.Clear();

        foreach (var section in _settingSections.Values)
            section.Children.Clear();

        foreach (var section in _settingSections.Values)
        {
            if (!string.IsNullOrEmpty(section.ParentUniqueName) &&
                _settingSections.TryGetValue(section.ParentUniqueName, out var parent))
            {
                parent.Children.Add(section);
            }
            else
            {
                _rootSections.Add(section);
            }
        }

        static int CompareSections(SettingSection a, SettingSection b)
        {
            int posCmp = a.WantedPosition.CompareTo(b.WantedPosition);
            return posCmp != 0 ? posCmp : string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
        }

        _rootSections.Sort(CompareSections);
        foreach (var section in _settingSections.Values)
            section.Children.Sort(CompareSections);
    }

    private readonly float _footerHeight = ImGui.CalcButtonSize("Save").Y + ImGui.GetStyle().FramePadding.Y * 3f;
    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        RebuildTreeIfNeeded();
        
        ImGui.SetNextWindowSize(new Vector2(560, 480), ImGuiCond.FirstUseEver);
        
        if (ImGui.Begin(Name, ref IsOpenInternal, IsDirty ? ImGuiWindowFlags.UnsavedDocument : ImGuiWindowFlags.None))
        {

            if (ImGui.BeginChild("##ProjectSettingsTableChild", new Vector2(0, -_footerHeight)))
            {
                if (ImGui.BeginTable("##ProjectSettingsTable", 2))
                {
                    ImGui.TableSetupColumn("Menu", ImGuiTableColumnFlags.WidthStretch, 1f);
                    ImGui.TableSetupColumn("Content", ImGuiTableColumnFlags.WidthStretch, 5f);
                    ImGui.TableNextColumn();
                    DrawSettingsTree();

                    ImGui.TableNextColumn();
                    if (_selectedSection != null)
                        DrawSettingSection();
                    else
                    {
                        var first = _rootSections.FirstOrDefault();

                        if (first == null)
                        {
                            ImGui.TextDisabled("No settings available.");
                        }
                        else
                        {
                            _selectedSection = first;
                            _settingsView = null;
                        }
                    }

                    ImGui.EndTable();
                }
            }
            ImGui.EndChild();
            
            ImGui.Separator();
            if (ImGui.Button("Save"))
            {
                _settingsWrapper.NeedsSave = true;
            }
        }
        ImGui.End();
    }

    private void DrawSettingSection()
    {
        if (_settingsView == null && _selectedSection != null)
        {
            GlobalRouter.ActivateView(_selectedSection.ViewId, _settingsWrapper).OnSuccess(view =>
            {
                _settingsView = view;
            }).OnFailure((err) =>
            {
                Logger.Error(err);
            });
        }

        _settingsView?.Draw(EDrawAs.Content);
    }
    
    private string _searchQuery = string.Empty;

    private void DrawSettingsTree()
    {
        RebuildTreeIfNeeded();

        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##SettingsSearch", "Search settings...", ref _searchQuery, 128);
        ImGui.Separator();

        if (ImGui.BeginChild("##SettingsTreeScroll"))
        {
            foreach (var rootSection in _rootSections)
            {
                DrawSectionNode(rootSection);
            }
        }
        ImGui.EndChild();
    }

    private void DrawSectionNode(SettingSection section)
    {
        if (!string.IsNullOrWhiteSpace(_searchQuery) && !MatchesSearch(section, _searchQuery))
            return;

        bool hasChildren = section.Children.Count > 0;
        bool isSelected = _selectedSection?.UniqueName == section.UniqueName;

        ImGuiTreeNodeFlags flags = ImGuiTreeNodeFlags.SpanAvailWidth | ImGuiTreeNodeFlags.DefaultOpen;

        if (isSelected)
            flags |= ImGuiTreeNodeFlags.Selected;

        if (hasChildren)
        {
            flags |= ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.OpenOnDoubleClick;
        }
        else
        {
            flags |= ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.NoTreePushOnOpen;
        }

        bool isOpen = ImGui.TreeNodeEx($"{section.DisplayName}###{section.UniqueName}", flags);

        if (ImGui.IsItemClicked(ImGuiMouseButton.Left) && !ImGui.IsItemToggledOpen())
        {
            if (_settingsWrapper.IsDirty)
            {
                ImModal.Show("Are you sure?", () =>
                {
                    ImGui.Text("You have unsaved changes. Do you want to discard them?");
                    if (ImGui.Button("Yes, discard them", ImGuiExt.ButtonType.Warning))
                    {
                        _settingsWrapper.IsDirty = false;
                        _selectedSection = section;
                        _settingsView = null;
                        ImModal.CloseCurrent();
                    }

                    ImGui.SameLine();

                    if (ImGui.Button("No, do not discard them"))
                    {
                        ImModal.CloseCurrent();
                    }
                });
            }
            else
            {
                _selectedSection = section;
                _settingsView = null;
            }
        }

        if (hasChildren && isOpen)
        {
            foreach (var child in section.Children)
            {
                DrawSectionNode(child);
            }
            ImGui.TreePop();
        }
    }

    private static bool MatchesSearch(SettingSection section, string query)
    {
        if (section.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (var child in section.Children)
        {
            if (MatchesSearch(child, query))
                return true;
        }

        return false;
    }


    
}
