using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser : Window
{
    private const int MostSuggestions = 9;

    private static readonly string[] ColumnProperties = { "Name", "ShortName", "Category", "Mod", "Id" };
    private static readonly string[] ColumnTitles = { "Name", "Short name", "Category", "Mod", "Id" };
    private static readonly double[] ColumnWidths = { 300, 110, 170, 130, 200 };

    private readonly ItemLibrary _library;
    private readonly Snapshot _snapshot;
    private readonly SptInstall _install;
    private readonly StoreArt _art;
    private readonly TextBox _search = new TextBox();
    private readonly Popup _popup = new Popup();
    private readonly ListBox _suggestions = new ListBox();
    private readonly ComboBox _types = new ComboBox();
    private readonly ComboBox _mods = new ComboBox();
    private readonly CheckBox _unused = new CheckBox();
    private readonly ListView _list = new ListView();
    private readonly TextBlock _status = new TextBlock();
    private readonly StackPanel _details = new StackPanel();
    private readonly DispatcherTimer _pause = new DispatcherTimer();
    private readonly StudioPanel _studio;
    private bool _madePicture;

    private SortedDictionary<string, int> _modCounts = new SortedDictionary<string, int>();
    private SortedDictionary<string, int> _categoryCounts = new SortedDictionary<string, int>();
    private string _sortBy = "";
    private bool _sortDown;
    private bool _quiet;

    private readonly AppSettings? _browserSettings;

    public ItemBrowser(Snapshot snapshot, SptInstall install, string? studioFolder = null, AppSettings? browserSettings = null)
    {
        _studio = new StudioPanel(new StudioLink(studioFolder ?? install.StudioFolder, snapshot));
        _studio.PicturesMade += OnPicturesMade;
        _snapshot = snapshot;
        _install = install;
        _library = new ItemLibrary(snapshot, install.ReadBuilds());
        _browserSettings = browserSettings;
        if (browserSettings?.HiddenItemSources != null)
        {
            _library.HiddenSources.UnionWith(browserSettings.HiddenItemSources);
        }
        if (browserSettings?.HiddenItemTypes != null)
        {
            _library.HiddenTypes.UnionWith(browserSettings.HiddenItemTypes);
        }
        if (browserSettings?.HiddenItemCategories != null)
        {
            _library.HiddenCategories.UnionWith(browserSettings.HiddenItemCategories);
        }
        _art = new StoreArt(install);
        Title = "Browse items";
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = Math.Min(1580, SystemParameters.WorkArea.Width);
        Height = Math.Min(860, SystemParameters.WorkArea.Height);
        MinWidth = 1060;
        MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(12);
        root.Background = Ui.Brush("PageBrush");
        Content = root;

        _guide.Margin = new Thickness(0, 0, 0, 12);
        Place(root, _guide, Dock.Top);
        Place(root, BuildSearch(), Dock.Top);
        Place(root, BuildFilters(), Dock.Top);
        _status.Foreground = Ui.Brush("DimBrush");
        _status.VerticalAlignment = VerticalAlignment.Center;
        _bottom.Margin = new Thickness(0, 10, 0, 0);
        _bottom.Children.Add(_status);
        Place(root, _bottom, Dock.Bottom);

        DockPanel right = new DockPanel();
        right.Width = 306;
        right.Background = Ui.Brush("PanelBrush");
        right.Margin = new Thickness(10, 0, 0, 0);
        Place(right, _studio, Dock.Bottom);
        ScrollViewer side = new ScrollViewer();
        side.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        _details.Margin = new Thickness(10, 4, 10, 8);
        side.Content = _details;
        right.Children.Add(side);
        Place(root, right, Dock.Right);
        BuildTree();
        Place(root, _tree, Dock.Left);
        BuildList();
        root.Children.Add(_list);
        BuildGuide();

        _pause.Interval = TimeSpan.FromMilliseconds(120);
        _pause.Tick += delegate
        {
            _pause.Stop();
            Fill();
            ShowSuggestions();
        };
        Closed += delegate
        {
            _pause.Stop();
            _studio.Stop();
            _popup.IsOpen = false;
        };
        Deactivated += delegate
        {
            _popup.IsOpen = false;
        };
        root.Loaded += delegate
        {
            _search.Focus();
            _studio.Start();
            LoadMods();
        };

        FillFilters();
        Fill();
        ShowDetails();
    }

    public void FocusSearch()
    {
        _search.Focus();
    }

    public void HideSuggestions()
    {
        _popup.IsOpen = false;
    }

    public int ShownCount
    {
        get { return _list.Items.Count; }
    }

    public bool ModsKnown { get; private set; }

    public StudioPanel Studio
    {
        get { return _studio; }
    }

    public bool ShowsPicture
    {
        get { return _details.Children.Count > 0 && _details.Children[0] is Image; }
    }

    public ItemLibrary Library
    {
        get { return _library; }
    }

    public List<Suggestion> Suggestions
    {
        get { return _suggestions.ItemsSource as List<Suggestion> ?? new List<Suggestion>(); }
    }

    public FrameworkElement SuggestionBox
    {
        get { return (FrameworkElement)_popup.Child; }
    }

    public LibraryEntry? First
    {
        get { return _list.Items.Count > 0 ? (LibraryEntry)_list.Items[0] : null; }
    }

    public void SearchFor(string text)
    {
        _search.Text = text;
        _pause.Stop();
        Fill();
        ShowSuggestions();
    }

    public void ShowOnly(string type, string category, string mod)
    {
        ClearAll();
        Choose(_types, type);
        ChooseCategory(category);
        Choose(_mods, mod);
        Fill();
    }

    public void SelectFirst()
    {
        _list.SelectedIndex = 0;
    }

    public void SortBy(string property)
    {
        if (_sortBy != property)
        {
            _sortBy = property;
            _sortDown = false;
        }
        else if (!_sortDown)
        {
            _sortDown = true;
        }
        else
        {
            _sortBy = "";
            _sortDown = false;
        }

        NameColumns();
        Fill();
    }

    private static void Place(DockPanel root, UIElement child, Dock side)
    {
        DockPanel.SetDock(child, side);
        root.Children.Add(child);
    }

    private async void LoadMods()
    {
        if (_snapshot.Owners == null)
        {
            HashSet<string> modPresets = new HashSet<string>();
            try
            {
                List<LibraryEntry> entries = _library.Entries;
                _snapshot.Owners = await Task.Run(
                    delegate
                    {
                        return ItemLibrary.ReadOwners(_install, entries, modPresets);
                    }
                );
            }
            catch (Exception error)
            {
                _status.Text = "Couldn't read which mods the items are from: " + error.Message;
                return;
            }
            _snapshot.ModPresets = modPresets;
        }

        _library.SetOwners(_snapshot.Owners, _snapshot.ModPresets);
        ModsKnown = true;
        List<LibraryEntry> selected = Selected();
        FillFilters();
        Fill();
        if (_list.SelectionMode == SelectionMode.Single)
        {
            _list.SelectedItem = selected.Count > 0 ? selected[0] : null;
        }
        else
        {
            foreach (LibraryEntry entry in selected)
            {
                _list.SelectedItems.Add(entry);
            }
        }
        ShowDetails();
    }

    private void BuildList()
    {
        GridView view = new GridView();
        for (int i = 0; i < ColumnProperties.Length; i++)
        {
            view.Columns.Add(MatchColumn(ColumnProperties[i], ColumnWidths[i]));
        }
        _list.View = view;
        _list.SizeChanged += delegate
        {
            double room = _list.ActualWidth - 36;
            if (room < 300)
            {
                return;
            }
            double id = room >= 790 ? 224 : 0;
            double shortName = room >= 640 ? 112 : 0;
            double remaining = room - id - shortName;
            foreach (GridViewColumn column in view.Columns)
            {
                switch (PropertyOf(column))
                {
                    case "Id":
                        column.Width = id;
                        break;
                    case "ShortName":
                        column.Width = shortName;
                        break;
                    case "Mod":
                        column.Width = Math.Floor(remaining * 0.26);
                        break;
                    case "Category":
                        column.Width = Math.Floor(remaining * 0.28);
                        break;
                    case "Name":
                        column.Width = Math.Floor(remaining * 0.46);
                        break;
                }
            }
        };
        NameColumns();
        _list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnColumnClick));
        _list.SelectionMode = SelectionMode.Extended;
        _list.SelectionChanged += delegate
        {
            ShowDetails();
        };
        _list.CommandBindings.Add(
            new CommandBinding(
                ApplicationCommands.Copy,
                delegate
                {
                    Copy(false);
                }
            )
        );
    }

    private static GridViewColumn MatchColumn(string property, double width)
    {
        FrameworkElementFactory text = new FrameworkElementFactory(typeof(HighlightText));
        text.SetBinding(HighlightText.FullTextProperty, new Binding(property == "Category" ? "ShortCategory" : property));
        text.SetBinding(ToolTipProperty, new Binding(property));
        text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        if (property == "Name" || property == "ShortName" || property == "Id")
        {
            Binding searched = new Binding("Tag");
            searched.RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListView), 1);
            text.SetBinding(HighlightText.SearchedProperty, searched);
        }

        GridViewColumn column = new GridViewColumn();
        column.Width = width;
        column.CellTemplate = new DataTemplate { VisualTree = text };
        return column;
    }

    private void OnColumnClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is GridViewColumnHeader header && header.Column != null)
        {
            SortBy(PropertyOf(header.Column));
        }
    }

    private static string PropertyOf(GridViewColumn column)
    {
        string title = ((string)column.Header).Split("  ")[0];
        return ColumnProperties[Array.IndexOf(ColumnTitles, title)];
    }

    private void NameColumns()
    {
        GridViewColumnCollection columns = ((GridView)_list.View).Columns;
        foreach (GridViewColumn column in columns)
        {
            int index = column.Header == null ? columns.IndexOf(column) : Array.IndexOf(ColumnProperties, PropertyOf(column));
            string arrow = "";
            if (_sortBy == ColumnProperties[index])
            {
                arrow = _sortDown ? "  ▼" : "  ▲";
            }
            column.Header = ColumnTitles[index] + arrow;
        }
    }

    private void Fill()
    {
        bool unused = _unused.IsChecked == true;
        List<LibraryEntry> entries = _library.Find(_search.Text, Chosen(_types), _category, Chosen(_mods), unused);
        if (_sortBy.Length > 0)
        {
            entries.Sort(CompareEntries);
        }

        _list.Tag = _search.Text;
        _list.ItemsSource = entries;
        _status.Text =
            entries.Count.ToString("N0", CultureInfo.InvariantCulture) + " found. " + (ModsKnown ? Hint() : "Looking up the mods...");
    }

    private string Hint()
    {
        if (!_picking)
        {
            return "Ctrl+C copies IDs. Ctrl+V adds them to a card.";
        }

        return _list.SelectionMode == SelectionMode.Single ? "" : "Hold Ctrl to select several. Weapons and armour include their parts.";
    }

    private int CompareEntries(LibraryEntry a, LibraryEntry b)
    {
        int order = string.Compare(SortText(a), SortText(b), StringComparison.OrdinalIgnoreCase);
        if (order == 0)
        {
            order = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }
        if (order == 0)
        {
            order = string.CompareOrdinal(a.Id, b.Id);
        }

        return _sortDown ? -order : order;
    }

    private string SortText(LibraryEntry entry)
    {
        switch (_sortBy)
        {
            case "ShortName":
                return entry.ShortName;
            case "Category":
                return entry.Category;
            case "Mod":
                return entry.Mod;
            case "Id":
                return entry.Id;
            default:
                return entry.Name;
        }
    }
}
