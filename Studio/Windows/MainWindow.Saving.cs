using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private const int MostUndo = 100;

    private void MarkUnsaved()
    {
        _unsaved = true;
        ShowTitle();
    }

    private void Changed()
    {
        MarkUnsaved();
        _pause.Stop();
        _pause.Start();
    }

    private void Remember()
    {
        _pause.Stop();
        string text = ProjectFiles.Build(_project).ToText();
        if (text != _current)
        {
            _undo.Add(_current);
            if (_undo.Count > MostUndo)
            {
                _undo.RemoveAt(0);
            }
            _redo.Clear();
            _current = text;
        }
        if (_unsaved)
        {
            Draft.Write(_project, text);
        }
        ShowHistory();
    }

    private void ShowHistory()
    {
        UndoButton.IsEnabled = _undo.Count > 0;
        RedoButton.IsEnabled = _redo.Count > 0;
    }

    public void Undo()
    {
        Remember();
        Step(_undo, _redo, "Undone");
    }

    public void Redo()
    {
        Remember();
        Step(_redo, _undo, "Done again");
    }

    private void Step(List<string> from, List<string> to, string said)
    {
        if (from.Count == 0)
        {
            return;
        }

        string text = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        to.Add(_current);
        _current = text;

        string tabKey = _tab?.Key ?? "";
        string offerId = _offer?.Id ?? "";
        TabProject old = _project;
        _project = ProjectFiles.FromData(ProjectData.FromText(text), old.Folder, _install, Draft.OriginalsOf(old));
        _project.LoadedImages.UnionWith(old.LoadedImages);
        _project.LoadedIds.UnionWith(old.LoadedIds);
        _project.LoadedParts.UnionWith(old.LoadedParts);
        _tab = _project.FindByKey(tabKey);
        if (_tab == null && _browsing.Length == 0 && _project.Tabs.Count > 0)
        {
            _tab = _project.Tabs[0];
        }
        _offer = null;
        foreach (OfferModel offer in _tab?.Offers ?? new List<OfferModel>())
        {
            if (offer.Id == offerId)
            {
                _offer = offer;
            }
        }

        MarkUnsaved();
        Draft.Write(_project, text);
        ShowAll();
        Status.Text = said;
    }

    private bool MayDropChanges()
    {
        if (!_unsaved)
        {
            return true;
        }

        MessageBoxResult answer = MessageBox.Show(
            "Save your changes to '" + _project.Name + "' first?",
            "Expansion Store Studio",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question
        );
        if (answer == MessageBoxResult.Cancel)
        {
            return false;
        }
        if (answer == MessageBoxResult.Yes)
        {
            return SaveWork();
        }

        _pause.Stop();
        _unsaved = false;
        Draft.Delete();
        return true;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = !MayDropChanges() || !MayLeaveAddons();
        if (!e.Cancel)
        {
            ResetWorkspaces();
            _pause.Stop();
            _settings.Save();
        }
    }

    private void OnNew(object sender, RoutedEventArgs e)
    {
        if (MayDropChanges())
        {
            StartNewProject();
        }
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (!NeedSnapshot() || !MayDropChanges())
        {
            return;
        }

        OpenWindow window = new OpenWindow(_install!);
        window.Owner = DesignWindow;
        if (window.ShowDialog() == true)
        {
            OpenProject(ProjectFiles.Load(window.Picked, _install));
            Status.Text = "Opened '" + _project.Name + "'.";
        }
    }

    private void OnSaveWork(object sender, RoutedEventArgs e)
    {
        SaveWork();
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        SaveProject();
    }

    public bool SaveWork()
    {
        if (!NeedSnapshot())
        {
            return false;
        }

        Remember();
        GiveId();
        FillMissingPictures();
        _project.RequiresStoreVersion = _snapshot!.StoreVersion;
        try
        {
            string folder = Projects.WorkFolderFor(_project, _install!);
            if (!string.Equals(folder, _project.Folder, StringComparison.OrdinalIgnoreCase))
            {
                Projects.KeepOlderWork(folder);
            }
            ProjectFiles.Save(_project, folder);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Ui.Warn("Your work couldn't be saved: " + error.Message);
            return false;
        }

        _current = ProjectFiles.Build(_project).ToText();
        _unsaved = false;
        Draft.Delete();
        _settings.Save();
        CheckIfInStore();
        ShowAll();
        Status.Text =
            "Saved at " + DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture) + (_inStore ? "." : ". Not in your store yet.");
        return true;
    }

    public bool SaveProject()
    {
        if (!SaveWork())
        {
            return false;
        }

        try
        {
            Projects.CopyToStore(_project.Folder!, Projects.StoreFolderFor(_project.Id, _install!));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Ui.Warn("Saved, but not in your store: " + error.Message);
            return false;
        }

        CheckIfInStore();
        ShowAll();
        int problems = 0;
        foreach (CheckResult result in ProjectChecker.Check(_project, _snapshot!))
        {
            problems += result.IsError ? 1 : 0;
        }
        Status.Text =
            problems == 0
                ? "Saved to your store. Restart the SPT server to see it."
                : "Saved to your store, but " + problems + " problem(s) left. Press 'Check' to see them.";
        return true;
    }

    private void CheckIfInStore()
    {
        _inStore =
            _install != null
            && _project.Id.Length > 0
            && Projects.IsInStore(_project.Folder, Projects.StoreFolderFor(_project.Id, _install));
    }

    private string NameForId()
    {
        bool plain = _project.Name == "My add-on";
        List<TabModel> sorted = _project.SortedTabs();
        return plain && sorted.Count > 0 ? sorted[0].Name : _project.Name;
    }

    private string FreeId(string wanted)
    {
        string id = wanted;
        int number = 2;
        while (
            Directory.Exists(Path.Combine(_install!.ExtensionsFolder, id))
            || Directory.Exists(Path.Combine(Projects.Folder, id))
            || AddonIdTaken(id)
        )
        {
            id = wanted + "-" + number;
            number++;
        }

        return id;
    }

    private bool AddonIdTaken(string id)
    {
        foreach (AddonEntry addon in _snapshot!.Addons)
        {
            if (string.Equals(addon.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void FillMissingPictures()
    {
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Linked)
                {
                    continue;
                }

                if (offer.Card == null)
                {
                    offer.Card = ImageTool.MakeCardBackdrop(offer.Shape.PixelWidth, offer.Shape.PixelHeight);
                }
                if (offer.Wide == null)
                {
                    offer.Wide = OfferEditor.WideFrom(offer);
                }
            }
        }

        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Linked && offer.Source != null && offer.Card == null)
                {
                    offer.Card =
                        offer.Ratio == offer.Source.Ratio
                            ? offer.Source.Card
                            : ImageTool.MakeCardBackdrop(offer.Shape.PixelWidth, offer.Shape.PixelHeight);
                }
            }
        }
    }

    private void OnCheck(object sender, RoutedEventArgs e)
    {
        if (!NeedSnapshot())
        {
            return;
        }

        GiveId();
        List<CheckResult> results = ProjectChecker.Check(_project, _snapshot!);
        if (results.Count == 0)
        {
            MessageBox.Show("No problems found.", "Check", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        CheckWindow window = new CheckWindow(results);
        window.Owner = DesignWindow;
        if (window.ShowDialog() == true && window.Picked?.Tab != null)
        {
            Select(window.Picked.Tab, window.Picked.Offer);
        }
    }

    private void GiveId()
    {
        if (_project.Id.Length == 0)
        {
            _project.Id = FreeId(Ids.Slug(NameForId()));
        }
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        if (!NeedSnapshot() || !SaveWork())
        {
            return;
        }

        ExportWindow window = new ExportWindow(_project, _snapshot!, ProjectChecker.Check(_project, _snapshot!));
        window.Owner = DesignWindow;
        if (window.ShowDialog() != true)
        {
            return;
        }

        SaveFileDialog dialog = new SaveFileDialog();
        dialog.FileName = _project.Id + "-" + _project.Version + ".zip";
        dialog.Filter = "Zip file|*.zip";
        if (Directory.Exists(_settings.ExportFolder))
        {
            dialog.InitialDirectory = _settings.ExportFolder;
        }
        if (dialog.ShowDialog(DesignWindow) != true)
        {
            return;
        }

        if (_project.Folder != null && Projects.IsInside(Path.GetDirectoryName(dialog.FileName)!, _project.Folder))
        {
            MessageBox.Show(DesignWindow, "Pick a folder outside the add-on, or the zip would end up inside itself.", "Export");
            return;
        }

        ProjectFiles.ExportAddon(_project, _install!, dialog.FileName, window.InsideMod);
        Status.Text = "Exported to " + dialog.FileName;
    }
}
