using System.Globalization;
using System.IO;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    public void FindInstallOnStart()
    {
        SptInstall? install = SptInstall.Find(_settings.GameFolder) ?? SptInstall.Find(AppContext.BaseDirectory);
        if (install != null)
        {
            UseInstall(install);
        }
        else if (_settings.GuideSeen)
        {
            PickFolder();
        }

        OfferDraft();
        if (!_settings.GuideSeen)
        {
            _guide.Open(_install == null ? 0 : _settings.GuideStep);
        }
    }

    private void OfferDraft()
    {
        Draft? draft = Draft.Find();
        if (draft == null)
        {
            return;
        }

        string when = draft.SavedAt.ToString("d MMM HH:mm", CultureInfo.InvariantCulture);
        if (Ui.Ask("'" + draft.Name + "' had changes that weren't saved (" + when + "). Bring them back?"))
        {
            RestoreDraft(draft);
        }
        else
        {
            Draft.Delete();
        }
    }

    public void RestoreDraft(Draft draft)
    {
        OpenProject(draft.Restore(_install));
        MarkUnsaved();
        Status.Text = "Brought back your unsaved changes. Press 'Save' to keep them.";
    }

    public void UseInstall(SptInstall install)
    {
        if (!MayLeaveAddons())
        {
            return;
        }
        ResetWorkspaces();
        _install = install;
        StoreFont.Load(install.WebFolder);
        ApplyAppearance();
        _settings.GameFolder = install.GameFolder;
        _settings.Save();
        LoadSnapshot();
    }

    private void LoadSnapshot()
    {
        _snapshot = null;
        _storePage = null;
        _itemGrids = null;
        DataStatus.Text = "No SPT folder connected";
        _preview.ShowProblem(StorePreview.NoFolder);
        if (_install == null)
        {
            ShowAll();
            return;
        }

        if (!_install.HasStoreFiles)
        {
            DataStatus.Text = "Expansion Store files missing";
            _preview.ShowProblem(
                "The Expansion Store in this SPT folder isn't complete.\n\nInstall the Expansion Store server mod again, then press 'SPT folder'."
            );
            ShowAll();
            return;
        }

        if (!File.Exists(_install.SnapshotPath) || !File.Exists(_install.StorePagePath))
        {
            DataStatus.Text = "No store data yet";
            _preview.ShowProblem(
                "No store data yet. Start the SPT server once with the Expansion Store installed, then press 'SPT folder' again."
            );
            Ui.Warn("Start the SPT server once with the Expansion Store installed, then press 'SPT folder' again.");
            return;
        }

        try
        {
            _storePage = StorePage.Load(_install.StorePagePath);
            _snapshot = Snapshot.Load(_install.SnapshotPath);
            _install.UsePictures(_snapshot.Pictures);
            _itemGrids = PreviewItemGrids.Load(_install.ExtensionsFolder);
        }
        catch (Exception error)
        {
            DataStatus.Text = "Store data unreadable";
            Ui.Warn("The store data couldn't be read: " + error.Message + "\n\nStart the SPT server once to write it again.");
            return;
        }

        string written = File.GetLastWriteTime(_install.SnapshotPath).ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture);
        DataStatus.Text =
            _snapshot.Items.Count.ToString("N0", CultureInfo.InvariantCulture) + " items · Server start " + written;
        _ = _preview.Start(_install);
        if (_tab == null && _browsing.Length == 0)
        {
            Browse("6a4a25c93f6f25450e4ace3f");
        }
        ShowAll();
    }

    private void StartNewProject()
    {
        TabProject project = new TabProject();
        project.Name = "My add-on";
        project.Author = _settings.Author;
        UseProject(project);
        Status.Text = "New add-on";
    }

    public void OpenProject(TabProject project)
    {
        UseProject(project);
        Status.Text = "Opened " + project.Name;
    }

    private void UseProject(TabProject project)
    {
        _pause.Stop();
        _project = project;
        GoTo(FirstTab(), null);
        _unsaved = false;
        _undo.Clear();
        _redo.Clear();
        _current = ProjectFiles.Build(project).ToText();
        CheckIfInStore();
        if (_tab == null && _storePage != null)
        {
            Browse("6a4a25c93f6f25450e4ace3f");
        }
        ShowAll();
    }

    private void PickFolder()
    {
        OpenFolderDialog dialog = new OpenFolderDialog();
        dialog.Title = "Pick your SPT folder";
        if (_settings.GameFolder.Length > 0)
        {
            dialog.InitialDirectory = _settings.GameFolder;
        }
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        SptInstall? install = SptInstall.Find(dialog.FolderName);
        if (install == null)
        {
            Ui.Warn("The Expansion Store server mod isn't in that folder. Pick the folder SPT is installed in.");
            return;
        }

        UseInstall(install);
    }
}
