using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public enum DropSpot
{
    None,
    Before,
    After,
    Into,
}

public partial class ProjectTree : Grid
{
    private readonly StackPanel _rowsPanel = new StackPanel();
    private readonly Canvas _overlay = new Canvas();
    private readonly Border _line = new Border();
    private readonly List<TreeRow> _rows = new List<TreeRow>();

    private TabProject _project = new TabProject();
    private Snapshot? _snapshot;
    private SptInstall? _install;
    private TabModel? _tab;
    private OfferModel? _offer;

    private TreeRow? _dragging;
    private Point _start;
    private bool _moving;
    private TreeRow? _target;
    private DropSpot _spot;

    public ProjectTree()
    {
        _overlay.IsHitTestVisible = false;
        _line.Background = Ui.Brush("GoldBrush");
        _line.Visibility = Visibility.Collapsed;
        _overlay.Children.Add(_line);
        Children.Add(_rowsPanel);
        Children.Add(_overlay);
    }

    public event Action<TabModel, OfferModel?>? Picked;
    public event Action<TabModel, TabModel, DropSpot>? TabDropped;
    public event Action<TabModel, OfferModel, TabModel, OfferModel?, DropSpot>? CardDropped;
    public event Action? AddTab;
    public event Action? AddToStore;
    public event Action<TabModel>? AddSubTab;
    public event Action<TabModel>? CopyTab;
    public event Action<TabModel>? DeleteTab;
    public event Action<TabModel, OfferModel>? CopyCard;
    public event Action<TabModel, OfferModel>? DeleteCard;

    public List<TreeRow> Rows
    {
        get { return _rows; }
    }

    public void Show(TabProject project, Snapshot? snapshot, SptInstall? install, TabModel? tab, OfferModel? offer, string search)
    {
        _project = project;
        _snapshot = snapshot;
        _install = install;
        _tab = tab;
        _offer = offer;
        _rowsPanel.Children.Clear();
        _rows.Clear();

        string[] words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0)
        {
            ShowFound(words);
            return;
        }

        List<TabModel> sorted = project.SortedTabs();
        AddSection(
            "My tabs",
            "+ New tab",
            delegate
            {
                AddTab?.Invoke();
            },
            "A tab of its own in the store's category list"
        );
        bool any = false;
        foreach (TabModel entry in sorted)
        {
            if (IsOwnPlace(entry))
            {
                AddTabRow(entry, entry.ParentId != null ? 1 : 0);
                any = true;
            }
        }
        if (!any)
        {
            AddNote("None yet.");
        }

        AddSection(
            "Store tabs",
            "+ Add",
            delegate
            {
                AddToStore?.Invoke();
            },
            "Add cards or a sub-tab to the store's tabs"
        );
        any = false;
        foreach (TabModel entry in sorted)
        {
            if (!IsOwnPlace(entry))
            {
                AddTabRow(entry, 0);
                any = true;
            }
        }
        foreach (TabModel entry in project.Tabs)
        {
            if (entry.IsPlacement)
            {
                AddTabRow(entry, 0);
                any = true;
            }
        }
        if (!any)
        {
            AddNote("Nothing yet. Press + Add.");
        }
    }

    private bool IsOwnPlace(TabModel tab)
    {
        return tab.ParentId == null || _project.FindTab(tab.ParentId) != null;
    }

    private void ShowFound(string[] words)
    {
        AddSection("Found", null, null, null);
        int found = 0;
        foreach (TabModel tab in _project.Tabs)
        {
            if (Matches(words, tab.ShownName(_snapshot)))
            {
                AddTabRow(tab, 0, false);
                found++;
            }

            foreach (OfferModel offer in tab.Offers)
            {
                OfferModel shown = offer.Shown;
                if (Matches(words, shown.Name + " " + shown.Subtitle + " " + shown.Description + " " + shown.Id + " " + GivesText(shown)))
                {
                    AddCardRow(tab, offer, 0, tab.ShownName(_snapshot));
                    found++;
                }
            }
        }
        if (found == 0)
        {
            AddNote("No tab, card or item with that name in this add-on.");
        }
    }

    private string GivesText(OfferModel offer)
    {
        if (_snapshot == null)
        {
            return "";
        }

        string text = "";
        foreach (ItemLine line in offer.Items)
        {
            text += " " + _snapshot.ItemName(line.Tpl);
        }
        foreach (TreeLine line in offer.Trees)
        {
            text += " " + _snapshot.ItemName(line.RootTpl);
        }
        foreach (CustomizationLine line in offer.Customizations)
        {
            text += " " + _snapshot.FindCustomization(line.Id)?.Name;
        }

        return text;
    }

    private static bool Matches(string[] words, string text)
    {
        foreach (string word in words)
        {
            if (!text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private void AddSection(string title, string? button, Action? click, string? help)
    {
        DockPanel row = new DockPanel();
        row.Margin = new Thickness(4, 12, 0, 4);
        if (button != null && click != null)
        {
            Button add = new Button();
            add.Content = button;
            add.ToolTip = help;
            add.Padding = new Thickness(9, 3, 9, 4);
            add.Click += delegate
            {
                click();
            };
            DockPanel.SetDock(add, Dock.Right);
            row.Children.Add(add);
        }
        TextBlock text = new TextBlock();
        text.Text = title.ToUpperInvariant();
        text.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        text.FontSize = 13;
        text.Foreground = Ui.Brush("DimBrush");
        text.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(text);
        _rowsPanel.Children.Add(row);
    }

    private void AddNote(string text)
    {
        TextBlock note = new TextBlock();
        note.Text = text;
        note.Foreground = Ui.Brush("DimBrush");
        note.TextWrapping = TextWrapping.Wrap;
        note.Margin = new Thickness(4, 2, 4, 4);
        _rowsPanel.Children.Add(note);
    }

    private void AddTabRow(TabModel tab, int level, bool withCards = true)
    {
        System.Windows.Media.ImageSource? icon = ImageTool.TryRead(tab.Icon?.File, 60);
        string note = tab.Offers.Count + (tab.Offers.Count == 1 ? " card" : " cards");
        string where = "";
        if (tab.IsPlacement)
        {
            TabEntry? target = _snapshot?.FindTab(tab.TargetTabId!);
            icon = target == null ? null : ImageTool.TryRead(_install?.FindStoreImage(target.IconUrl), 60);
            where = tab.AtTop ? "Before store cards" : "After store cards";
        }
        else if (!IsOwnPlace(tab))
        {
            where = "In " + (_snapshot == null ? "the store" : Snapshot.NameOf(_snapshot.Tabs, tab.ParentId!));
        }

        TreeRow row = MakeRow(tab, null, icon, 24, tab.ShownName(_snapshot), where, note, level, tab == _tab && _offer == null);
        ContextMenu menu = new ContextMenu();
        if (!tab.IsPlacement)
        {
            if (tab.ParentId == null)
            {
                AddMenu(
                    menu,
                    "Add a sub-tab",
                    delegate
                    {
                        AddSubTab?.Invoke(tab);
                    }
                );
            }
            AddMenu(
                menu,
                "Duplicate with its cards",
                delegate
                {
                    CopyTab?.Invoke(tab);
                }
            );
        }
        AddMenu(
            menu,
            tab.IsPlacement ? "Take my cards out of this tab" : "Delete",
            delegate
            {
                DeleteTab?.Invoke(tab);
            }
        );
        row.Box.ContextMenu = menu;

        if (withCards && tab == _tab)
        {
            foreach (OfferModel offer in tab.InReadingOrder())
            {
                AddCardRow(tab, offer, level + 1, "");
            }
        }
    }

    private void AddCardRow(TabModel tab, OfferModel offer, int level, string where)
    {
        OfferModel shown = offer.Shown;
        string price = offer.Linked && offer.Source == null ? "" : shown.Price.ToString("N0", CultureInfo.InvariantCulture) + " TC";
        if (shown.IsGroup)
        {
            where = where.Length > 0 ? where + ", group" : "Group of " + shown.Parts.Count;
        }
        else if (offer.Linked && where.Length == 0)
        {
            where = "Also shown here";
        }

        TreeRow row = MakeRow(tab, offer, ImageTool.TryRead(offer.Card?.File, 90), 34, shown.Name, where, price, level, offer == _offer);
        ContextMenu menu = new ContextMenu();
        if (!offer.Linked)
        {
            AddMenu(
                menu,
                "Duplicate",
                delegate
                {
                    CopyCard?.Invoke(tab, offer);
                }
            );
        }
        AddMenu(
            menu,
            offer.Linked ? "Take out of this tab" : "Delete",
            delegate
            {
                DeleteCard?.Invoke(tab, offer);
            }
        );
        row.Box.ContextMenu = menu;
    }

    private static void AddMenu(ContextMenu menu, string label, Action click)
    {
        MenuItem item = new MenuItem();
        item.Header = label;
        item.Click += delegate
        {
            click();
        };
        menu.Items.Add(item);
    }

    private TreeRow MakeRow(
        TabModel tab,
        OfferModel? offer,
        System.Windows.Media.ImageSource? picture,
        double pictureSize,
        string name,
        string where,
        string note,
        int level,
        bool picked
    )
    {
        Border box = new Border();
        box.Background = picked ? Ui.Brush("PickedBrush") : Brushes.Transparent;
        box.BorderBrush = picked ? Ui.Brush("GoldBrush") : Brushes.Transparent;
        box.BorderThickness = new Thickness(3, 0, 0, 0);
        box.Margin = new Thickness(level * 10, 0, 0, 2);
        box.Padding = new Thickness(6, 4, 6, 4);
        box.Cursor = Cursors.Hand;

        DockPanel content = new DockPanel();
        TextBlock handle = new TextBlock();
        handle.Text = "";
        handle.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        handle.Foreground = Ui.Brush("DimBrush");
        handle.FontSize = 14;
        handle.Width = 15;
        handle.VerticalAlignment = VerticalAlignment.Center;
        handle.Cursor = Cursors.SizeNS;
        handle.ToolTip = "Drag to move";
        handle.Visibility = tab.IsPlacement && offer == null ? Visibility.Hidden : Visibility.Visible;
        content.Children.Add(handle);

        Border frame = new Border();
        frame.Width = pictureSize;
        frame.Height = pictureSize;
        frame.Margin = new Thickness(0, 0, 10, 0);
        frame.Background = picture == null ? Ui.Brush("FieldBrush") : Brushes.Transparent;
        Image image = new Image();
        image.Source = picture;
        image.Stretch = Stretch.Uniform;
        frame.Child = image;
        content.Children.Add(frame);

        TextBlock right = new TextBlock();
        right.Text = note;
        right.Foreground = offer != null ? Ui.Brush("GoldBrush") : Ui.Brush("DimBrush");
        right.VerticalAlignment = VerticalAlignment.Center;
        right.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(right, Dock.Right);
        content.Children.Add(right);

        StackPanel texts = new StackPanel();
        texts.VerticalAlignment = VerticalAlignment.Center;
        TextBlock title = new TextBlock();
        title.Text = name;
        title.FontSize = 14;
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        texts.Children.Add(title);
        if (where.Length > 0)
        {
            TextBlock small = new TextBlock();
            small.Text = where;
            small.FontSize = 12;
            small.Foreground = Ui.Brush("DimBrush");
            small.TextTrimming = TextTrimming.CharacterEllipsis;
            texts.Children.Add(small);
        }
        content.Children.Add(texts);
        box.Child = content;

        TreeRow row = new TreeRow();
        row.Tab = tab;
        row.Offer = offer;
        row.Box = box;
        box.MouseEnter += delegate
        {
            if (!picked)
            {
                box.Background = Ui.Brush("HoverBrush");
            }
        };
        box.MouseLeave += delegate
        {
            if (!picked)
            {
                box.Background = Brushes.Transparent;
            }
        };
        box.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
        {
            _dragging = row;
            _start = e.GetPosition(this);
            _moving = false;
            box.CaptureMouse();
            e.Handled = true;
        };
        box.MouseMove += OnMove;
        box.MouseLeftButtonUp += OnUp;
        box.LostMouseCapture += delegate
        {
            StopDrag();
        };
        _rows.Add(row);
        _rowsPanel.Children.Add(box);
        return row;
    }
}
