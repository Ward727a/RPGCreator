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
using Hexa.NET.ImGui;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGCreator.Editor.ImGuiLib;
using RPGCreator.SDK.Common.Logging;
using RPGCreator.SDK.Modules.Editor.Ui;
using RPGCreator.SDK.Projects;
using RPGCreator.SDK.Services.EngineService;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace RPGCreator.Editor.UI.Views;

public class EngineLauncher : SimpleEditorUiWindow
{
    private readonly IProjectsManager _projectsManager;
    private readonly Game _game;

    public static ImGuiWindowFlags Flags =>
        ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoDocking |
        ImGuiWindowFlags.NoResize |
        ImGuiWindowFlags.NoCollapse;

    private readonly ImAnimPointer<Vector4> _errorNameAnimInt =
        ImAnim.Create(ImGui.GetStyle().Colors[(int)ImGuiCol.Text], ImGuiExt.Colors.Error, .3f);
    private readonly ImAnimPointer<Vector4> _errorProjectAnimInt =
        ImAnim.Create(ImGui.GetStyle().Colors[(int)ImGuiCol.Text], ImGuiExt.Colors.Error, .3f);

    private readonly Texture2D _rpgCreatorLogo;
    public ImTextureRef RpgCreatorLogoImGui { get; set; }

    private readonly Dictionary<string, IBaseProject> _projectMetadataCache = new();
    public IBaseProject? _selectedProject = null;

    private string _searchQuery = string.Empty;
    private bool _isCreatingNewProject = false;
    private bool _deleteFoldersToo;
    private bool _deleteProject = false;
    private bool _editProject = false;
    private bool _openProject = false;

    public EngineLauncher(
        IProjectsManager projectsManager,
        ImGuiRenderer imGuiRenderer,
        GraphicsDevice graphicsDevice,
        Game game,
        IEditorViewContext context,
        EditorViewDefinition definition) : base(context, definition)
    {
        _rpgCreatorLogo = LoadImageFromDisk(graphicsDevice, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "logo.png"));
        RpgCreatorLogoImGui = imGuiRenderer.BindTexture(_rpgCreatorLogo);
        _projectsManager = projectsManager;
        _game = game;
        ImAnim.Stop(_errorNameAnimInt);
        ImAnim.Stop(_errorProjectAnimInt);
    }

    public Texture2D LoadImageFromDisk(GraphicsDevice graphicsDevice, string filePath)
    {
        using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var value = Texture2D.FromStream(graphicsDevice, fileStream);
        value.Name = "FromLoadImageFromDisk_InEditor";
        return value;
    }

    public override void OnOpened()
    {
        ImGui.SetNextWindowFocus();
    }

    public override void OnClosed()
    {
        ImAnim.Destroy(_errorNameAnimInt);
        ImAnim.Destroy(_errorProjectAnimInt);
    }

    public override void Draw(EDrawAs drawAs = EDrawAs.Unknown)
    {
        ImGuiViewportPtr viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.WorkPos);
        ImGui.SetNextWindowSize(viewport.WorkSize);
        ImGui.SetNextWindowViewport(viewport.ID);

        if (ImGui.Begin(Name, Flags))
        {
            if (ImGui.BeginTable("##LauncherMainTable", 2, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable))
            {
                ImGui.TableSetupColumn("##ProjectsListCol", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("##RightDetailsCol", ImGuiTableColumnFlags.WidthFixed, 420f);

                // --- LEFT COLUMN: Toolbar & Projects Table (matches CharacterMgr / SkillMgr style) ---
                ImGui.TableNextColumn();
                DrawLeftProjectsColumn();

                // --- RIGHT COLUMN: Selected Project Inspector OR New Project Form ---
                ImGui.TableNextColumn();
                if (_isCreatingNewProject)
                {
                    DrawNewProjectPanel();
                }
                else
                {
                    DrawSelectedProjectInspector();
                }

                ImGui.EndTable();
            }

            DrawDeletePopup();
            DrawEditProjectPopup();
            DrawOpenLoadingPopup();
        }
        ImGui.End();
    }

    #region Left Column: Projects List

    private void DrawLeftProjectsColumn()
    {
        // Toolbar (identical pattern to your Asset Managers)
        if (ImGui.Button("New Project", ImGuiExt.ButtonType.Success))
        {
            _isCreatingNewProject = true;
        }

        ImGui.SameLine();
        ImGui.BeginDisabled(_selectedProject == null);

        if (ImGui.Button("Open"))
        {
            _openProject = true;
        }

        ImGui.SameLine();
        if (ImGui.Button("Edit##Edit_project"))
        {
            _editProject = true;
        }

        ImGui.SameLine();
        if (ImGui.Button("Delete##delete_project", ImGuiExt.ButtonType.Error))
        {
            _deleteProject = true;
        }

        ImGui.EndDisabled();

        ImGui.SameLine();
        ImGui.SetNextItemWidth(-1f);
        ImGui.InputTextWithHint("##SearchProjects", "Search project...", ref _searchQuery, 128);

        ImGui.Separator();

        var projectLinks = _projectsManager.GetAllProjects();
        if (projectLinks.Count == 0)
        {
            ImGui.TextDisabled("No projects found. Click 'New Project' to create one.");
            return;
        }

        if (ImGui.BeginTable("##ProjectsTable", 4, ImGuiTableFlags.BordersInner | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable | ImGuiTableFlags.ScrollY))
        {
            ImGui.TableSetupColumn("##Logo", ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoResize, 32f);
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthFixed, 180f);
            ImGui.TableSetupColumn("Version", ImGuiTableColumnFlags.WidthFixed, 80f);
            ImGui.TableSetupColumn("Directory", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableHeadersRow();

            for (int i = 0; i < projectLinks.Count; i++)
            {
                var link = projectLinks[i];
                if (!_projectMetadataCache.TryGetValue(link.ProjectLastKnownPath, out var proj))
                {
                    if (_projectsManager.TryGetProject(link.ProjectLastKnownPath, out proj) && proj != null)
                    {
                        _projectMetadataCache[link.ProjectLastKnownPath] = proj;
                    }
                }

                if (proj == null) continue;

                var meta = proj.MetaData;
                if (!string.IsNullOrWhiteSpace(_searchQuery) &&
                    !meta.Name.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) &&
                    !meta.Directory.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ImGui.PushID(i);
                ImGui.TableNextRow();

                // Column 1: Icon + Full-row Selectable
                ImGui.TableNextColumn();
                var pos = ImGui.GetCursorPos();
                bool isSelected = _selectedProject?.MetaData.Unique == meta.Unique && !_isCreatingNewProject;

                if (ImGui.Selectable("##SelectProj", isSelected, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowDoubleClick, new Vector2(0, 32)))
                {
                    _selectedProject = proj;
                    _isCreatingNewProject = false;

                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                    {
                        _openProject = true;
                    }
                }

                ImGui.SetCursorPos(pos);
                ImGui.Image(RpgCreatorLogoImGui, new Vector2(32, 32));

                // Column 2: Name
                ImGui.TableNextColumn();
                ImGui.AlignTextToFramePadding();
                ImGui.TextEllipsis(meta.Name);

                // Column 3: Engine Version
                ImGui.TableNextColumn();
                ImGui.AlignTextToFramePadding();
                ImGui.TextDisabled($"v{meta.EditorVersion}");

                // Column 4: Directory
                ImGui.TableNextColumn();
                ImGui.AlignTextToFramePadding();
                ImGui.TextDisabled(meta.Directory);

                ImGui.PopID();
            }

            ImGui.EndTable();
        }
    }

    #endregion

    #region Right Column: Selected Project Inspector

    private void DrawSelectedProjectInspector()
    {
        ImGui.SeparatorText("Project Details");

        if (_selectedProject == null)
        {
            ImGui.TextDisabled("Select a project on the left to view its details, or double-click a project to open it.");
            return;
        }

        var meta = _selectedProject.MetaData;

        ImGui.Image(RpgCreatorLogoImGui, new Vector2(64, 64));
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.Text(meta.Name);
        ImGui.TextDisabled($"Engine Version: v{meta.EditorVersion}");
        ImGui.TextDisabled(meta.Authors.Count > 0
            ? $"Authors: {string.Join(", ", meta.Authors)}"
            : "Authors: None");
        ImGui.EndGroup();

        ImGui.SeparatorText("Description");
        if (string.IsNullOrWhiteSpace(meta.Description))
        {
            ImGui.TextDisabled("No description available.");
        }
        else
        {
            ImGui.TextWrapped(meta.Description);
        }

        ImGui.SeparatorText("Location");
        ImGui.TextWrapped(meta.Directory);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (ImGui.Button("Open Project", ImGuiExt.ButtonType.Success))
        {
            _openProject = true;
        }

        ImGui.SameLine();
        if (ImGui.Button("Edit"))
        {
            _editProject = true;
        }

        ImGui.SameLine();
        if (ImGui.Button("Delete", ImGuiExt.ButtonType.Error))
        {
            _deleteProject = true;
        }
    }

    #endregion

    #region Right Column: New Project Panel

    private string _newProjectName = "";
    private string _newProjectDescription = "";
    private string _newProjectFolder = "";
    private bool _missingField;

    private void DrawNewProjectPanel()
    {
        ImGui.SeparatorText("Create New Project");

        ImGui.TextColored(ImAnim.Get(_errorNameAnimInt), "(*) Project Name:");
        ImGui.SetNextItemWidth(-1f);
        ImGui.InputText("##NewProjectName", ref _newProjectName, 256);

        ImGui.Spacing();
        ImGui.Text("Description:");
        ImGui.SetNextItemWidth(-1f);
        ImGui.InputTextMultiline("##NewProjectDescription", ref _newProjectDescription, 256, new Vector2(-1f, 90f));

        ImGui.Spacing();
        ImGui.TextColored(ImAnim.Get(_errorProjectAnimInt), "(*) Project Folder:");

        var availWidth = ImGui.GetContentRegionAvail().X;
        var buttonSize = ImGui.CalcButtonSize("Choose...");
        var spacing = ImGui.GetStyle().ItemSpacing.X;

        ImGui.SetNextItemWidth(availWidth - buttonSize.X - spacing);
        ImGui.InputText("##NewProjectFolder", ref _newProjectFolder, 256);
        ImGui.SameLine();
        ImGui.OpenFolderDialogButton("Choose...", new ImGuiExt.FolderDialogParameters(_game.Window.Handle, folders =>
        {
            if (folders.Length > 0)
            {
                _newProjectFolder = folders[0];
            }
        })
        {
            DefaultLocation = _newProjectFolder
        });

        ImGui.Spacing();
        ImGui.TextDisabled("All fields with a '(*)' are required. The folder must be empty.");
        ImGui.Separator();

        if (ImGui.Button("Create Project", ImGuiExt.ButtonType.Success))
        {
            ValidateAndCreateProject();
        }

        ImGui.SameLine();
        if (ImGui.Button("Cancel"))
        {
            _isCreatingNewProject = false;
        }
    }

    private void ValidateAndCreateProject()
    {
        _missingField = false;

        if (string.IsNullOrWhiteSpace(_newProjectName))
        {
            if (ImAnim.IsReverse(_errorNameAnimInt))
                ImAnim.Reverse(_errorNameAnimInt);
            ImAnim.Start(_errorNameAnimInt);
            _missingField = true;
        }

        if (string.IsNullOrWhiteSpace(_newProjectFolder) || !Directory.Exists(_newProjectFolder))
        {
            if (ImAnim.IsReverse(_errorProjectAnimInt))
                ImAnim.Reverse(_errorProjectAnimInt);
            ImAnim.Start(_errorProjectAnimInt);
            ImNotify.Show("Invalid Folder", "Please select a valid existing folder.", NotifyType.Error);
            return;
        }

        if (Directory.GetFiles(_newProjectFolder).Length > 0 ||
            Directory.GetDirectories(_newProjectFolder).Length > 0)
        {
            ImNotify.Show("Directory not empty", "The selected project folder is not empty. Please select an empty folder.", NotifyType.Error);
            if (ImAnim.IsReverse(_errorProjectAnimInt))
                ImAnim.Reverse(_errorProjectAnimInt);
            ImAnim.Start(_errorProjectAnimInt);
            return;
        }

        if (!_missingField)
        {
            _projectsManager.CreateProject(_newProjectName.Trim(), _newProjectFolder, _newProjectDescription);
            ImNotify.Show("Project Created", $"The project '{_newProjectName}' has been created successfully.", NotifyType.Success);
            _newProjectName = "";
            _newProjectDescription = "";
            _newProjectFolder = "";
            _isCreatingNewProject = false;
        }
    }

    #endregion

    #region Popups (Delete, Edit, Loading)

    private void DrawDeletePopup()
    {
        if (_deleteProject)
        {
            ImGui.OpenPopup("Are you sure?");
            _deleteProject = false;
        }

        if (ImGui.BeginPopupModal("Are you sure?", ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_selectedProject == null)
            {
                ImGui.CloseCurrentPopup();
            }
            else
            {
                ImGui.Text("Are you sure that you want to delete the project '");
                ImGui.SameLine(0f, 0f);
                ImGui.TextColored(ImGuiExt.Colors.Error, _selectedProject.MetaData.Name);
                ImGui.SameLine(0f, 0f);
                ImGui.Text("'?");
                ImGui.TextDisabled("This action cannot be undone!");
                ImGui.Separator();

                ImGui.Checkbox("Also delete the project folder from disk", ref _deleteFoldersToo);
                if (_deleteFoldersToo)
                {
                    ImGui.TextColored(ImGuiExt.Colors.Error, "WARNING: This will delete EVERYTHING in the project folder!");
                }

                ImGui.Separator();

                if (ImGui.Button("Yes, delete it", ImGuiExt.ButtonType.Error))
                {
                    _projectsManager.DeleteProject(_selectedProject);

                    if (_deleteFoldersToo && Directory.Exists(_selectedProject.MetaData.Directory))
                    {
                        Directory.Delete(_selectedProject.MetaData.Directory, true);
                    }

                    _projectMetadataCache.Remove(_selectedProject.MetaData.Directory);
                    _deleteFoldersToo = false;
                    ImNotify.Show("Project deleted", $"Project '{_selectedProject.MetaData.Name}' deleted.", NotifyType.Error);
                    _selectedProject = null;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.SameLine();
                if (ImGui.Button("Cancel"))
                {
                    ImGui.CloseCurrentPopup();
                }
            }
            ImGui.EndPopup();
        }
    }

    private string _editedProjectName = "";
    private string _editedProjectDescription = "";
    private string _editedNewProjectAuthor = "";
    private List<string> _editedProjectAuthors = [];

    private void DrawEditProjectPopup()
    {
        if (_editProject && _selectedProject != null)
        {
            ImGui.OpenPopup("Edit Project");
            _editProject = false;

            _editedProjectName = _selectedProject.MetaData.Name;
            _editedProjectDescription = _selectedProject.MetaData.Description;
            _editedProjectAuthors = [.. _selectedProject.MetaData.Authors];
        }

        if (ImGui.BeginPopupModal("Edit Project", ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_selectedProject == null)
            {
                ImGui.CloseCurrentPopup();
            }
            else
            {
                ImGui.InputText("Name", ref _editedProjectName, 256);
                ImGui.InputTextMultiline("Description", ref _editedProjectDescription, 256, new Vector2(300, 80));

                ImGui.SeparatorText("Authors");
                ImGui.InputTextWithHint("##NewAuthor", "Author name...", ref _editedNewProjectAuthor, 256);
                ImGui.SameLine();
                if (ImGui.Button("Add") && !string.IsNullOrWhiteSpace(_editedNewProjectAuthor))
                {
                    _editedProjectAuthors.Add(_editedNewProjectAuthor.Trim());
                    _editedNewProjectAuthor = "";
                }

                for (int i = _editedProjectAuthors.Count - 1; i >= 0; i--)
                {
                    ImGui.Text($"- {_editedProjectAuthors[i]}");
                    ImGui.SameLine();
                    if (ImGui.SmallButton($"Remove##{i}"))
                    {
                        _editedProjectAuthors.RemoveAt(i);
                    }
                }

                ImGui.Separator();

                if (ImGui.Button("Save", ImGuiExt.ButtonType.Success))
                {
                    _selectedProject.MetaData.Name = _editedProjectName;
                    _selectedProject.MetaData.Description = _editedProjectDescription;
                    _selectedProject.MetaData.Authors = _editedProjectAuthors;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.SameLine();
                if (ImGui.Button("Cancel"))
                {
                    ImGui.CloseCurrentPopup();
                }
            }
            ImGui.EndPopup();
        }
    }

    private void DrawOpenLoadingPopup()
    {
        if (_openProject)
        {
            ImGui.OpenPopup("Loading, please wait...");
            _openProject = false;
        }

        if (ImGui.BeginPopupModal("Loading, please wait...", ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_selectedProject == null)
            {
                ImGui.CloseCurrentPopup();
            }
            else
            {
                ImGui.CenteredText("Loading project, please wait...", ImGuiExt.CenteringDirection.Horizontal);
                ImGui.Spacing();
                ImGui.IndeterminateProgressBar("##LoadingBar", new Vector2(300, 20), new Vector4(0.2f, 0.6f, 0.2f, 1.0f), new Vector4(0.3f, 0.3f, 0.3f, 1.0f));
                _projectsManager.OpenProject(_selectedProject);
                ImGui.CloseCurrentPopup();
                EditorWindowManager.Close(this);
            }
            ImGui.EndPopup();
        }
    }

    #endregion
}