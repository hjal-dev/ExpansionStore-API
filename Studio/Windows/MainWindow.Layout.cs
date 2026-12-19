using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private bool _fullscreen;
    private WindowState _oldState;
    private string _previewTab = "";
    private string _previewProduct = "";
    private GridLength _projectWidth = new GridLength(260);
    private GridLength _inspectorWidth = new GridLength(362);
    private bool _projectOpen = true;
    private bool _inspectorOpen = true;

    private void ToggleProject(object sender, RoutedEventArgs args)
    {
        ShowSide(true, !_projectOpen);
    }

    private void ToggleInspector(object sender, RoutedEventArgs args)
    {
        ShowSide(false, !_inspectorOpen);
    }

    private void ShowSide(bool project, bool open)
    {
        ColumnDefinition column = Workspace.ColumnDefinitions[project ? 0 : 4];
        ColumnDefinition splitter = Workspace.ColumnDefinitions[project ? 1 : 3];
        if (column.Width.Value > 0)
        {
            if (project)
            {
                _projectWidth = column.Width;
            }
            else
            {
                _inspectorWidth = column.Width;
            }
        }
        if (!_fullscreen)
        {
            if (project)
            {
                _projectOpen = open;
            }
            else
            {
                _inspectorOpen = open;
            }
        }
        column.MinWidth = open ? (project ? 220 : 348) : 0;
        column.Width = open ? (project ? _projectWidth : _inspectorWidth) : new GridLength(0);
        splitter.Width = new GridLength(open ? 4 : 0);
        DockPanel panel = project ? ProjectSide : EditorSide;
        panel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        Button button = project ? ProjectToggle : InspectorToggle;
        button.ToolTip = (open ? "Hide " : "Show ") + (project ? "project tree" : "inspector");
        button.Content = (open ? "" : "+ ") + (project ? "Project" : "Inspector");
    }

    private void ToggleFullscreen(object sender, RoutedEventArgs args)
    {
        SetFullscreen(!_fullscreen);
    }

    private void SetFullscreen(bool fullscreen)
    {
        if (fullscreen && (!_preview.IsReady || !_preview.ShowsStore || ShownTabId.Length == 0))
        {
            Status.Text = "Open a store tab to preview it in fullscreen.";
            return;
        }
        if (_fullscreen == fullscreen)
        {
            return;
        }

        Window window = DesignWindow;
        _fullscreen = fullscreen;
        Visibility chrome = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        if (window == this)
        {
            Rail.Visibility = chrome;
        }
        ViewTools.Visibility = chrome;
        Toolbar.Visibility = chrome;
        Footer.Visibility = chrome;
        PreviewTools.Visibility = chrome;
        GuideHost.Visibility = chrome;
        ShowSide(true, !fullscreen && _projectOpen);
        ShowSide(false, !fullscreen && _inspectorOpen);
        _preview.Closer = !fullscreen && CloserBox.IsChecked == true;
        if (fullscreen)
        {
            _previewTab = ShownTabId;
            _previewProduct = _product;
            _oldState = window.WindowState;
            window.WindowState = WindowState.Normal;
            window.WindowStyle = WindowStyle.None;
            window.ResizeMode = ResizeMode.NoResize;
            window.WindowState = WindowState.Maximized;
            Centre.SizeChanged += FitStore;
            FitStore(this, null);
        }
        else
        {
            Centre.SizeChanged -= FitStore;
            PreviewHost.Width = double.NaN;
            PreviewHost.Height = double.NaN;
            window.WindowState = WindowState.Normal;
            window.ResizeMode = ResizeMode.CanResize;
            window.WindowStyle = WindowStyle.SingleBorderWindow;
            window.WindowState = _oldState;
        }
        ShowPage();
    }

    private void FitStore(object sender, SizeChangedEventArgs? args)
    {
        double width = Math.Min(Centre.ActualWidth, Centre.ActualHeight * 16 / 9);
        PreviewHost.Width = width;
        PreviewHost.Height = width * 9 / 16;
    }

    private void BrowseFullscreen(string type, JsonObject message)
    {
        if (type == "tab")
        {
            string id = ItemTrees.Text(message, "tab");
            _previewTab = MakePreview()?.PageToShow(id) ?? id;
            _previewProduct = "";
        }
        else if (type == "product")
        {
            _previewProduct = ItemTrees.Text(message, "offer");
        }
        else if (type == "back")
        {
            _previewProduct = "";
        }
        else
        {
            return;
        }
        ShowPage();
    }
}
