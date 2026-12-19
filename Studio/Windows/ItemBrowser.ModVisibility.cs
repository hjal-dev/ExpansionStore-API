using System.Windows;
using System.Windows.Controls;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    private Button? _manageMods;
    private Button? _manageTypes;
    private Button? _manageCategories;

    private void ManageTypes()
    {
        if (_browserSettings != null)
        {
            SortedSet<string> types = new SortedSet<string>(Data.ItemLibrary.Types, StringComparer.CurrentCultureIgnoreCase);
            ManageVisibility("Manage types", types, _library.HiddenTypes, _manageTypes, hidden =>
                _browserSettings.HiddenItemTypes = hidden
            );
        }
    }

    private void ManageCategories()
    {
        if (_browserSettings != null)
        {
            SortedSet<string> categories = new SortedSet<string>(
                _library.CountCategories("", true, includeHidden: true).Keys,
                StringComparer.CurrentCultureIgnoreCase
            );
            ManageVisibility(
                "Manage categories",
                categories,
                _library.HiddenCategories,
                _manageCategories,
                hidden => _browserSettings.HiddenItemCategories = hidden,
                allowOnly: false
            );
        }
    }

    private void ManageMods()
    {
        if (_browserSettings == null)
        {
            return;
        }

        SortedSet<string> sources = new SortedSet<string>(
            _library.CountMods("", true, includeHidden: true).Keys,
            StringComparer.CurrentCultureIgnoreCase
        );
        ManageVisibility("Manage mods", sources, _library.HiddenSources, _manageMods, hidden =>
            _browserSettings.HiddenItemSources = hidden
        );
    }

    private void ManageVisibility(
        string title,
        SortedSet<string> sources,
        HashSet<string> hidden,
        Button? button,
        Action<List<string>> store,
        bool allowOnly = true
    )
    {
        sources.UnionWith(hidden);
        ModVisibilityWindow window = new ModVisibilityWindow(title, sources, hidden, allowOnly);
        window.Owner = button == null ? null : Window.GetWindow(button);
        if (window.ShowDialog() != true)
        {
            return;
        }

        hidden.Clear();
        hidden.UnionWith(window.Hidden);
        store(new List<string>(new SortedSet<string>(hidden, StringComparer.OrdinalIgnoreCase)));
        _browserSettings?.Save();

        HideSuggestions();
        _treeShows = "";
        FillFilters(rebuildTypes: true);
        Fill();
    }
}

internal sealed class ModVisibilityWindow : FormWindow
{
    private readonly SortedSet<string> _sources;
    private readonly TextBox _search;
    private readonly StackPanel _rows = new StackPanel();

    private readonly bool _allowOnly;

    public ModVisibilityWindow(string title, SortedSet<string> sources, HashSet<string> hidden, bool allowOnly)
        : base(title, "Apply", 560, 560)
    {
        _sources = sources;
        _allowOnly = allowOnly;
        Hidden = new HashSet<string>(hidden, StringComparer.OrdinalIgnoreCase);
        _search = Ui.TextField(Form, "Search", "", _ => ShowSources());
        Ui.Button(
            Ui.Buttons(Form),
            "Show all",
            delegate
            {
                Hidden.Clear();
                ShowSources();
            }
        );
        Form.Children.Add(_rows);
        ShowSources();
    }

    public HashSet<string> Hidden { get; }

    private void ShowSources()
    {
        _rows.Children.Clear();
        foreach (string source in _sources)
        {
            if (!source.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            Button only = new Button { Content = "Show only", ToolTip = "Show only " + source };
            DockPanel.SetDock(only, Dock.Right);
            only.Click += delegate
            {
                Hidden.UnionWith(_sources);
                Hidden.Remove(source);
                ShowSources();
            };
            if (_allowOnly)
            {
                row.Children.Add(only);
            }

            CheckBox visible = new CheckBox
            {
                Content = source,
                IsChecked = !Hidden.Contains(source),
                VerticalAlignment = VerticalAlignment.Center,
            };
            visible.Checked += delegate
            {
                Hidden.Remove(source);
            };
            visible.Unchecked += delegate
            {
                Hidden.Add(source);
            };
            row.Children.Add(visible);
            _rows.Children.Add(row);
        }
    }
}
