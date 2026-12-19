using System.Globalization;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class AddonsWindow : Window
{
    private readonly HashSet<TextBox> _invalidPrices = new HashSet<TextBox>();
    public Button SaveButton { get; } = new Button();
    private readonly List<Expander> _sections = new List<Expander>();
    private readonly Dictionary<string, string> _offerTabs = new Dictionary<string, string>();
    private readonly Snapshot _snapshot;
    private readonly SptInstall _install;
    private readonly AddonOverrides _overrides;

    public bool HasChanges { get; private set; }

    public AddonsWindow(Snapshot snapshot, SptInstall install, bool embedded = false)
    {
        _snapshot = snapshot;
        _install = install;
        _overrides = AddonOverrides.Load(install.OverridesPath);

        Title = "Installed add-ons";
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = 780;
        MinWidth = 540;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(12);
        root.Background = Ui.Brush("PageBrush");
        Content = root;

        Button save = SaveButton;
        save.Content = "Save changes";
        save.Style = (Style)Application.Current.FindResource("GoldButton");
        save.HorizontalAlignment = HorizontalAlignment.Right;
        save.Margin = new Thickness(0, 10, 0, 0);
        save.Click += delegate
        {
            if (_invalidPrices.Count > 0)
            {
                Ui.Warn("Enter a positive whole number or leave the price blank. Check the highlighted fields.");
                return;
            }
            _overrides.Save(_install.OverridesPath);
            HasChanges = false;
            if (!embedded)
            {
                DialogResult = true;
            }
            MessageBox.Show(
                "Saved. Restart the SPT server to use the changes.",
                "Installed add-ons",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        };
        if (embedded)
        {
            save.Margin = new Thickness(0);
        }
        else
        {
            DockPanel.SetDock(save, Dock.Bottom);
            root.Children.Add(save);
        }

        DockPanel tools = new DockPanel();
        DockPanel.SetDock(tools, Dock.Top);
        root.Children.Add(tools);
        WrapPanel actions = Ui.Buttons(tools);
        DockPanel.SetDock(actions, Dock.Right);
        Ui.Button(
            actions,
            "Expand all",
            delegate
            {
                ExpandAll(true);
            }
        );
        Ui.Button(
            actions,
            "Collapse all",
            delegate
            {
                ExpandAll(false);
            }
        );
        TextBlock label = new TextBlock();
        label.Text = "Search";
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Margin = new Thickness(0, 0, 8, 0);
        tools.Children.Add(label);
        TextBox search = new TextBox();
        search.ToolTip = "Find an add-on, author, tab or offer";
        search.Margin = new Thickness(0, 0, 10, 0);
        search.VerticalAlignment = VerticalAlignment.Center;
        tools.Children.Add(search);
        ReadTabs(StorePage.Load(install.StorePagePath)?.Content);

        TextBlock help = new TextBlock();
        help.Text = "Leave a price blank to use the original price. Restart the server after saving.";
        help.Foreground = Ui.Brush("DimBrush");
        help.TextWrapping = TextWrapping.Wrap;
        DockPanel.SetDock(help, Dock.Top);
        root.Children.Add(help);

        ScrollViewer scroll = new ScrollViewer();
        StackPanel list = new StackPanel();
        list.Margin = new Thickness(0, 0, 14, 0);
        scroll.Content = list;
        root.Children.Add(scroll);

        if (_snapshot.Addons.Count == 0)
        {
            Ui.Label(list, "No add-ons were installed when the SPT server last started.");
        }
        foreach (AddonEntry addon in _snapshot.Addons)
        {
            AddAddon(list, addon);
        }
        TextBlock empty = new TextBlock();
        empty.Text = "No matching add-ons";
        empty.Visibility = Visibility.Collapsed;
        list.Children.Add(empty);
        search.TextChanged += delegate
        {
            string query = search.Text.Trim();
            int matches = 0;
            foreach (UIElement child in list.Children)
            {
                if (child is Expander section && section.Tag is string keywords)
                {
                    bool match = keywords.Contains(query, StringComparison.OrdinalIgnoreCase);
                    section.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                    if (match)
                    {
                        matches++;
                    }
                }
            }
            empty.Visibility = query.Length > 0 && matches == 0 ? Visibility.Visible : Visibility.Collapsed;
            scroll.ScrollToTop();
        };
    }

    private void ReadTabs(JsonObject? store)
    {
        if (store?["menu"] is not JsonArray menu || store["pages"] is not JsonArray pages)
        {
            return;
        }

        Dictionary<string, string> tabs = new Dictionary<string, string>();
        foreach (JsonNode? node in menu)
        {
            if (node is JsonObject item && item["pageId"] is JsonValue page)
            {
                tabs[page.ToString()] = ItemTrees.Text(item, "id");
            }
        }
        foreach (JsonNode? node in pages)
        {
            if (node is JsonObject page && tabs.TryGetValue(ItemTrees.Text(page, "id"), out string? tab))
            {
                ReadBlocks(page["blocks"], tab);
            }
        }
    }

    private void ReadBlocks(JsonNode? node, string tab)
    {
        if (node is JsonArray list)
        {
            foreach (JsonNode? child in list)
            {
                ReadBlocks(child, tab);
            }
        }
        else if (node is JsonObject block)
        {
            string id = ItemTrees.Text(block, "offerId");
            if (id.Length > 0)
            {
                _offerTabs.TryAdd(id, tab);
            }
            foreach (KeyValuePair<string, JsonNode?> field in block)
            {
                ReadBlocks(field.Value, tab);
            }
        }
    }

    private void ExpandAll(bool expanded)
    {
        foreach (Expander section in _sections)
        {
            section.IsExpanded = expanded;
        }
    }

    private StackPanel Section(Panel parent, TextBlock title, bool expanded)
    {
        Expander section = new Expander();
        section.Header = title;
        section.IsExpanded = expanded;
        section.Margin = new Thickness(0, 5, 0, 0);
        section.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        StackPanel body = new StackPanel();
        body.Margin = new Thickness(12, 0, 4, 6);
        section.Content = body;
        parent.Children.Add(section);
        if (!expanded)
        {
            Style hover = new Style(typeof(Expander), section.Style);
            Trigger over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            over.Setters.Add(new Setter(Control.BackgroundProperty, Ui.Brush("PickedBrush")));
            hover.Triggers.Add(over);
            section.Style = hover;
        }
        _sections.Add(section);
        return body;
    }

    private void AddAddon(Panel parent, AddonEntry addon)
    {
        Dictionary<string, List<OfferEntry>> groups = new Dictionary<string, List<OfferEntry>>();
        int count = 0;
        foreach (OfferEntry offer in _snapshot.Offers)
        {
            if (offer.AddonId != addon.Id)
            {
                continue;
            }
            string tab = _offerTabs.GetValueOrDefault(offer.Id, "");
            if (!groups.TryGetValue(tab, out List<OfferEntry>? offers))
            {
                offers = new List<OfferEntry>();
                groups.Add(tab, offers);
            }
            offers.Add(offer);
            count++;
        }

        string label = addon.Name + "  " + addon.Version + (addon.Author.Length > 0 ? "  by " + addon.Author : "");
        label += "    " + count + (count == 1 ? " offer" : " offers");
        TextBlock title = new TextBlock();
        title.FontWeight = FontWeights.SemiBold;
        title.TextWrapping = TextWrapping.Wrap;
        void UpdateTitle(bool on)
        {
            title.Text = label + "    " + (on ? "Enabled" : "Disabled");
            if (addon.Problem != null)
            {
                title.Text += "    Not loaded";
            }
        }
        UpdateTitle(!_overrides.IsDisabled(addon.Id));
        StackPanel into = Section(parent, title, false);
        Expander section = (Expander)into.Parent;
        System.Text.StringBuilder keywords = new System.Text.StringBuilder(label);
        if (addon.Problem != null)
        {
            Ui.Label(into, "Not loaded: " + addon.Problem);
        }

        if (addon.FromCode)
        {
            TextBlock note = new TextBlock();
            note.Text = "This mod sets prices at runtime. Your overrides take priority.";
            note.Foreground = Ui.Brush("DimBrush");
            note.TextWrapping = TextWrapping.Wrap;
            into.Children.Add(note);
        }

        Ui.Toggle(
            into,
            "Switched on",
            !_overrides.IsDisabled(addon.Id),
            delegate(bool on)
            {
                HasChanges = true;
                _overrides.SetDisabled(addon.Id, !on);
                UpdateTitle(on);
            }
        );

        foreach (KeyValuePair<string, List<OfferEntry>> group in groups)
        {
            TabEntry? tab = _snapshot.FindTab(group.Key);
            string name = tab?.Name ?? "Other offers";
            if (tab?.ParentId != null && _snapshot.FindTab(tab.ParentId) is TabEntry category)
            {
                name = category.Name + " / " + name;
            }
            TextBlock heading = new TextBlock();
            heading.Text = name + " (" + group.Value.Count + ")";
            heading.TextWrapping = TextWrapping.Wrap;
            StackPanel rows = Section(into, heading, true);
            AddOffers(rows, group.Value);
            keywords.AppendLine(name);
            foreach (OfferEntry offer in group.Value)
            {
                keywords.AppendLine(offer.Name);
            }
        }
        section.Tag = keywords.ToString();
    }

    private static TextBlock AddColumn(DockPanel row, string text, double width, string brush)
    {
        TextBlock column = new TextBlock();
        column.Text = text;
        column.FontSize = 13;
        column.Foreground = Ui.Brush(brush);
        column.VerticalAlignment = VerticalAlignment.Center;
        if (!double.IsNaN(width))
        {
            column.Width = width;
            column.TextAlignment = TextAlignment.Right;
            column.Margin = new Thickness(0, 0, row.Children.Count == 0 ? 0 : 16, 0);
            DockPanel.SetDock(column, Dock.Right);
        }
        row.Children.Add(column);
        return column;
    }

    private void AddOffers(Panel into, List<OfferEntry> offers)
    {
        DockPanel header = new DockPanel();
        header.Margin = new Thickness(0, 6, 0, 2);
        AddColumn(header, "YOUR PRICE", 90, "DimBrush");
        AddColumn(header, "BASE PRICE", 108, "DimBrush");
        AddColumn(header, "STATUS", 106, "DimBrush");
        AddColumn(header, "OFFER", double.NaN, "DimBrush");
        into.Children.Add(header);
        foreach (OfferEntry offer in offers)
        {
            DockPanel row = new DockPanel();
            row.Margin = new Thickness(0, 3, 0, 0);
            TextBox price = new TextBox();
            price.Width = 90;
            price.TextAlignment = TextAlignment.Right;
            price.ToolTip = "Your own price. Leave it empty to use the add-on's price";
            price.Text = _overrides.Prices.TryGetValue(offer.Id, out int own) ? own.ToString(CultureInfo.InvariantCulture) : "";
            price.TextChanged += delegate
            {
                HasChanges = true;
                _invalidPrices.Remove(price);
                if (price.Text.Trim().Length == 0)
                {
                    _overrides.Prices.Remove(offer.Id);
                    price.BorderBrush = Ui.Brush("LineBrush");
                }
                else if (int.TryParse(price.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0)
                {
                    _overrides.Prices[offer.Id] = number;
                    price.BorderBrush = Ui.Brush("LineBrush");
                }
                else
                {
                    _invalidPrices.Add(price);
                    price.BorderBrush = Ui.Brush("ErrorBrush");
                }
            };
            DockPanel.SetDock(price, Dock.Right);
            row.Children.Add(price);

            TextBlock name = new TextBlock();
            AddColumn(row, offer.Price.ToString("N0", CultureInfo.InvariantCulture) + " TC", 108, "TextBrush");
            TextBlock status = AddColumn(
                row,
                offer.Purchasable ? "Available" : "Unavailable",
                106,
                offer.Purchasable ? "DimBrush" : "GoldBrush"
            );
            status.ToolTip = offer.Reason;
            name.Text = offer.Name;
            name.ToolTip = name.Text;
            name.Margin = new Thickness(0, 0, 10, 0);
            name.VerticalAlignment = VerticalAlignment.Center;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            row.Children.Add(name);
            into.Children.Add(row);
        }
    }
}
