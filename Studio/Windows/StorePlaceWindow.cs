using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class StorePlaceWindow : FormWindow
{
    private readonly Snapshot _snapshot;
    private readonly SptInstall _install;
    private readonly TabProject _project;
    private readonly StackPanel _choices = new StackPanel();
    private readonly List<Border> _tiles = new List<Border>();

    public StorePlaceWindow(Snapshot snapshot, SptInstall install, TabProject project)
        : base("Add to a store tab", "Add", 760, 720)
    {
        _snapshot = snapshot;
        _install = install;
        _project = project;

        Ui.Heading(Form, "1. Pick a tab of the store");
        Ui.Label(Form, "The store's own cards stay the same.");
        WrapPanel grid = new WrapPanel();
        grid.Margin = new Thickness(0, 8, 0, 0);
        foreach (TabEntry tab in snapshot.Tabs)
        {
            if (snapshot.TakesSubTabs(tab, project.Id))
            {
                AddTile(grid, tab, tab.Name);
                foreach (TabEntry child in snapshot.Tabs)
                {
                    if (child.ParentId == tab.Id && child.AddonId == null && child.OpenForCards)
                    {
                        AddTile(grid, child, tab.Name + ": " + child.Name);
                    }
                }
            }
        }
        Form.Children.Add(grid);
        Form.Children.Add(_choices);
        AllowAccept(false);
    }

    public TabEntry? Target { get; private set; }
    public bool AsSubTab { get; private set; }
    public bool AtTop { get; private set; }
    public List<OfferModel> Cards { get; } = new List<OfferModel>();

    private void AddTile(Panel into, TabEntry tab, string name)
    {
        if (tab.IsHiddenFor(_project.Id) || (!tab.OpenForCards && tab.ParentId != null))
        {
            return;
        }

        Border tile = new Border();
        tile.Width = 168;
        tile.Margin = new Thickness(0, 0, 8, 8);
        tile.Padding = new Thickness(10, 8, 10, 8);
        tile.Background = Ui.Brush("PanelBrush");
        tile.BorderBrush = Ui.Brush("LineBrush");
        tile.BorderThickness = new Thickness(2);
        tile.Cursor = System.Windows.Input.Cursors.Hand;
        Ui.BrightenOnHover(tile);
        StackPanel content = new StackPanel();
        content.Orientation = Orientation.Horizontal;
        content.Children.Add(
            new Image
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(0, 0, 10, 0),
                Source = ImageTool.TryRead(_install.FindStoreImage(tab.IconUrl), 60),
            }
        );
        TextBlock label = new TextBlock();
        label.Text = name;
        label.Width = 108;
        label.TextWrapping = TextWrapping.Wrap;
        label.VerticalAlignment = VerticalAlignment.Center;
        content.Children.Add(label);
        tile.Child = content;
        tile.MouseLeftButtonDown += delegate
        {
            foreach (Border other in _tiles)
            {
                other.BorderBrush = Ui.Brush("LineBrush");
            }
            tile.BorderBrush = Ui.Brush("GoldBrush");
            Choose(tab);
        };
        _tiles.Add(tile);
        into.Children.Add(tile);
    }

    public void Choose(TabEntry tab)
    {
        Target = tab;
        AsSubTab = !tab.OpenForCards;
        ShowChoices();
        AllowAccept(true);
    }

    private void ShowChoices()
    {
        TabEntry tab = Target!;
        _choices.Children.Clear();
        Ui.Heading(_choices, "2. What to add to " + tab.Name);

        if (tab.OpenForCards)
        {
            AddRadio(
                "My cards, at the top of the page",
                !AsSubTab && AtTop,
                delegate
                {
                    AsSubTab = false;
                    AtTop = true;
                    ShowChoices();
                }
            );
            AddRadio(
                "My cards, at the bottom of the page",
                !AsSubTab && !AtTop,
                delegate
                {
                    AsSubTab = false;
                    AtTop = false;
                    ShowChoices();
                }
            );
        }
        if (tab.ParentId == null)
        {
            AddRadio(
                "My own sub-tab, with its own page",
                AsSubTab,
                delegate
                {
                    AsSubTab = true;
                    ShowChoices();
                }
            );
        }
        if (AsSubTab)
        {
            return;
        }

        Ui.Heading(_choices, "3. Which cards");
        Ui.Label(_choices, "Select existing cards to include here.");
        foreach (TabModel own in _project.Tabs)
        {
            foreach (OfferModel offer in own.Offers)
            {
                if (!offer.Linked)
                {
                    Ui.Toggle(
                        _choices,
                        offer.Name
                            + "  ("
                            + own.ShownName(_snapshot)
                            + ", "
                            + offer.Price.ToString("N0", CultureInfo.InvariantCulture)
                            + " TC)",
                        Cards.Contains(offer),
                        delegate(bool on)
                        {
                            if (on)
                            {
                                Cards.Add(offer);
                            }
                            else
                            {
                                Cards.Remove(offer);
                            }
                        }
                    );
                }
            }
        }
    }

    private void AddRadio(string label, bool on, Action picked)
    {
        RadioButton button = new RadioButton();
        button.Content = label;
        button.IsChecked = on;
        button.Margin = new Thickness(0, 6, 0, 0);
        button.Click += delegate
        {
            picked();
        };
        _choices.Children.Add(button);
    }
}
