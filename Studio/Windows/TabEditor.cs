using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class TabEditor
{
    private const string OwnTab = "";

    private static string _backgroundFrom = "";
    private static string _backgroundFor = "";

    private const int BackgroundWidth = 1920;
    private const int BackgroundHeight = 1080;

    private readonly Window _owner;
    private readonly Panel _panel;
    private readonly TabProject _project;
    private readonly TabModel _tab;
    private readonly Snapshot? _snapshot;
    private readonly SptInstall? _install;

    public TabEditor(Window owner, Panel panel, TabProject project, TabModel tab, Snapshot? snapshot, SptInstall? install)
    {
        _owner = owner;
        _panel = panel;
        _project = project;
        _tab = tab;
        _snapshot = snapshot;
        _install = install;
    }

    public event Action? Edited;
    public event Action? Rebuilt;

    public void Show()
    {
        if (_tab.IsPlacement)
        {
            ShowPlacement();
            return;
        }

        TextBox name = Ui.TextField(
            _panel,
            "Name in the store",
            _tab.Name,
            delegate(string text)
            {
                _tab.Name = text;
                Edited?.Invoke();
            }
        );
        name.MaxLength = 40;
        name.FontSize = 16;

        List<KeyValuePair<string, string>> places = new List<KeyValuePair<string, string>>();
        places.Add(new KeyValuePair<string, string>(OwnTab, "A tab of its own"));
        foreach (TabModel other in _project.SortedTabs())
        {
            if (other != _tab && other.ParentId == null)
            {
                places.Add(new KeyValuePair<string, string>(other.Id, "Sub-tab of " + other.Name));
            }
        }
        if (_snapshot != null)
        {
            foreach (TabEntry other in _snapshot.Tabs)
            {
                if ((_snapshot.TakesSubTabs(other, _project.Id) || other.Id == _tab.ParentId) && _project.FindTab(other.Id) == null)
                {
                    places.Add(new KeyValuePair<string, string>(other.Id, "Sub-tab of the store's " + other.Name));
                }
            }
        }
        Ui.Choice(
            _panel,
            "Location",
            places,
            _tab.ParentId ?? OwnTab,
            delegate(string place)
            {
                _tab.ParentId = place == OwnTab ? null : place;
                Rebuilt?.Invoke();
            }
        );

        Ui.Heading(_panel, "Icon");
        StackPanel icons = new StackPanel();
        icons.Orientation = Orientation.Horizontal;
        icons.Children.Add(IconPreview(_tab.Icon, "#1E201D", "Normal"));
        icons.Children.Add(IconPreview(_tab.SelectedIcon, "#9E9C90", "Selected"));
        _panel.Children.Add(icons);
        WrapPanel buttons = Ui.Buttons(_panel);
        Ui.Button(buttons, "Store icon", PickStoreIcon, "Use an icon the store already has");
        Ui.Button(buttons, "Custom icon", PickIconFile, "A PNG with a transparent background works best");
        Ui.Button(buttons, "Selected icon", PickSelectedIconFile, "Shown while the tab is open");

        ShowBackground();

        Ui.Heading(_panel, "Page");
        Ui.Toggle(
            _panel,
            "Has its own page with cards",
            _tab.PageId != null,
            SetPage,
            "Switch this off for a tab that only holds sub-tabs"
        );
        ShowRandomSales();
    }

    private void ShowRandomSales()
    {
        if (_tab.Offers.Count == 0)
        {
            return;
        }

        int allowed = 0;
        foreach (OfferModel offer in _tab.Offers)
        {
            if (offer.Shown.RandomSale)
            {
                allowed++;
            }
        }

        Ui.Heading(_panel, "Random sales");
        Ui.Label(_panel, "The store can pick " + allowed + " of the " + _tab.Offers.Count + " cards in this tab for its Daily Deals.");
        WrapPanel buttons = Ui.Buttons(_panel);
        Ui.Button(buttons, "Allow for all cards", () => SetRandomSales(true), "Each card also has its own switch under its price");
        Ui.Button(buttons, "Turn off for all cards", () => SetRandomSales(false), "The store never touches these prices");
    }

    private void SetRandomSales(bool on)
    {
        foreach (OfferModel offer in _tab.Offers)
        {
            offer.Shown.RandomSale = on;
        }
        Rebuilt?.Invoke();
    }

    private void ShowPlacement()
    {
        string name = _tab.ShownName(_snapshot);
        Ui.Label(_panel, "These cards show up in the store's own " + name + " tab.");
        List<KeyValuePair<string, string>> places = new List<KeyValuePair<string, string>>();
        places.Add(new KeyValuePair<string, string>("top", "At the top, before the store's cards"));
        places.Add(new KeyValuePair<string, string>("bottom", "At the bottom, after the store's cards"));
        Ui.Choice(
            _panel,
            "Where on the page",
            places,
            _tab.AtTop ? "top" : "bottom",
            delegate(string place)
            {
                bool top = place == "top";
                foreach (TabModel other in _project.Tabs)
                {
                    if (other != _tab && other.TargetTabId == _tab.TargetTabId && other.AtTop == top)
                    {
                        Ui.Warn("You already have cards at the " + place + " of " + name + ". Move your cards there instead.");
                        Rebuilt?.Invoke();
                        return;
                    }
                }
                _tab.AtTop = top;
                Rebuilt?.Invoke();
            }
        );
        if (_tab.AtTop)
        {
            Ui.Label(_panel, "Other add-ons can use this spot too.");
        }
        ShowRandomSales();
    }

    private void SetPage(bool on)
    {
        if (!on && _tab.Offers.Count > 0)
        {
            if (!Ui.Ask("Remove all cards from this page? Total: " + _tab.Offers.Count))
            {
                Rebuilt?.Invoke();
                return;
            }
            foreach (OfferModel offer in _tab.Offers.ToArray())
            {
                OfferTools.RemoveOffer(_project, _tab, offer);
            }
        }

        _tab.PageId = on ? Ids.NewId() : null;
        Rebuilt?.Invoke();
    }

    private static StackPanel IconPreview(ImageRef? icon, string background, string caption)
    {
        StackPanel content = new StackPanel();
        content.Margin = new Thickness(0, 4, 12, 0);
        Border box = new Border();
        box.Width = 64;
        box.Height = 64;
        box.Background = (Brush)new BrushConverter().ConvertFromString(background)!;
        box.BorderBrush = Ui.Brush("LineBrush");
        box.BorderThickness = new Thickness(1);
        Image image = new Image();
        image.Width = 40;
        image.Height = 40;
        image.Source = ImageTool.TryRead(icon?.File);
        box.Child = image;
        content.Children.Add(box);
        Ui.Label(content, caption);
        return content;
    }

    private void PickStoreIcon()
    {
        if (_snapshot == null || _install == null)
        {
            Ui.Warn("Pick your SPT folder in the sidebar.");
            return;
        }

        IconPicker picker = new IconPicker(_snapshot, _install);
        picker.Owner = _owner;
        if (picker.ShowDialog() == true && picker.Picked != null)
        {
            _tab.Icon = new ImageRef { Url = picker.Picked.IconUrl, File = _install.FindStoreImage(picker.Picked.IconUrl) };
            _tab.SelectedIcon = new ImageRef
            {
                Url = picker.Picked.SelectedIconUrl,
                File = _install.FindStoreImage(picker.Picked.SelectedIconUrl),
            };
            Rebuilt?.Invoke();
        }
    }

    private void PickIconFile()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            _tab.Icon = ImageTool.MakeIcon(file);
            _tab.SelectedIcon = ImageTool.MakeSelectedIcon(file);
            Rebuilt?.Invoke();
        }
    }

    private TabModel BackgroundTarget()
    {
        if (_backgroundFrom == _tab.Id)
        {
            TabModel? chosen = _project.FindTab(_backgroundFor);
            if (chosen != null && BackgroundChoices().Contains(chosen))
            {
                return chosen;
            }
        }

        return _tab;
    }

    private List<TabModel> BackgroundChoices()
    {
        List<TabModel> choices = new List<TabModel>();
        TabModel? main = _tab.ParentId == null ? _tab : _project.FindTab(_tab.ParentId);
        if (main == null)
        {
            choices.Add(_tab);
            return choices;
        }

        choices.Add(main);
        choices.AddRange(OwnSubTabs(main));
        return choices;
    }

    private List<TabModel> OwnSubTabs(TabModel main)
    {
        List<TabModel> subTabs = new List<TabModel>();
        foreach (TabModel other in _project.SortedTabs())
        {
            if (other != main && other.ParentId == main.Id)
            {
                subTabs.Add(other);
            }
        }

        return subTabs;
    }

    private void ShowBackground()
    {
        Ui.Heading(_panel, "Background");
        TabModel target = BackgroundTarget();
        List<TabModel> choices = BackgroundChoices();
        if (choices.Count > 1)
        {
            List<KeyValuePair<string, string>> places = new List<KeyValuePair<string, string>>();
            foreach (TabModel choice in choices)
            {
                string text =
                    choice.ParentId == null
                        ? "The whole category: " + choice.Name + " and its sub-tabs"
                        : "Only the sub-tab: " + choice.Name;
                places.Add(new KeyValuePair<string, string>(choice.Id, text));
            }
            Ui.Choice(
                _panel,
                "Background for",
                places,
                target.Id,
                delegate(string id)
                {
                    _backgroundFrom = _tab.Id;
                    _backgroundFor = id;
                    Rebuilt?.Invoke();
                }
            );
        }
        else if (_tab.ParentId != null)
        {
            Ui.Label(_panel, "Only for this sub-tab.");
        }

        List<TabModel> different = new List<TabModel>();
        if (target.ParentId == null)
        {
            foreach (TabModel subTab in OwnSubTabs(target))
            {
                if (subTab.Background != null)
                {
                    different.Add(subTab);
                }
            }
        }
        if (different.Count > 0)
        {
            string names = "";
            foreach (TabModel subTab in different)
            {
                names += (names.Length > 0 ? ", " : "") + subTab.Name;
            }
            Ui.Label(_panel, "These sub-tabs have a background of their own: " + names + ".");
        }
        else if (target.ParentId != null && target.Background == null && _project.FindTab(target.ParentId)?.Background != null)
        {
            Ui.Label(_panel, "Using the category background.");
        }

        if (target.Background != null)
        {
            Border frame = new Border();
            frame.Width = 192;
            frame.Height = 108;
            frame.HorizontalAlignment = HorizontalAlignment.Left;
            frame.Margin = new Thickness(0, 4, 0, 0);
            frame.BorderBrush = Ui.Brush("LineBrush");
            frame.BorderThickness = new Thickness(1);
            Image picture = new Image();
            picture.Source = ImageTool.TryRead(target.Background.File, 400);
            picture.Stretch = Stretch.UniformToFill;
            frame.Child = picture;
            _panel.Children.Add(frame);
        }

        WrapPanel buttons = Ui.Buttons(_panel);
        Ui.Button(
            buttons,
            target.Background == null ? "Choose background" : "Change background",
            PickBackground,
            "Best size: 1920 x 1080 pixels"
        );
        if (target.Background?.Source != null)
        {
            Ui.Button(buttons, "Adjust background", AdjustBackground, "Move and zoom the background");
        }
        if (target != _tab && _tab.Background != null && target.Background != _tab.Background)
        {
            Ui.Button(
                buttons,
                "Use " + _tab.Name + "'s background",
                delegate
                {
                    target.Background = _tab.Background;
                    Rebuilt?.Invoke();
                },
                "Puts the same picture here"
            );
        }
        if (different.Count > 0)
        {
            Ui.Button(
                buttons,
                "Same for all sub-tabs",
                delegate
                {
                    foreach (TabModel subTab in different)
                    {
                        subTab.Background = null;
                    }
                    Rebuilt?.Invoke();
                },
                "Sub-tabs use this background too"
            );
        }
        if (target.Background != null)
        {
            Ui.Button(
                buttons,
                "Remove background",
                delegate
                {
                    target.Background = null;
                    Rebuilt?.Invoke();
                },
                target.ParentId == null ? "Use the store's normal background again" : "Use the whole category's background again"
            );
        }
    }

    private void PickBackground()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            BackgroundTarget().Background = ImageTool.MakeCard(file, BackgroundWidth, BackgroundHeight, true, new PictureAdjust());
            Rebuilt?.Invoke();
        }
    }

    private void AdjustBackground()
    {
        string? source = BackgroundTarget().Background?.Source;
        if (source == null || !System.IO.File.Exists(source))
        {
            Ui.Warn("The original picture is gone. Choose it again.");
            return;
        }

        PictureAdjuster adjuster = new PictureAdjuster(
            "Adjust background",
            source,
            BackgroundWidth,
            BackgroundHeight,
            true,
            BackgroundTarget().Background!.Adjust,
            false
        );
        adjuster.Owner = _owner;
        if (adjuster.ShowDialog() == true)
        {
            BackgroundTarget().Background = ImageTool.MakeCard(source, BackgroundWidth, BackgroundHeight, true, adjuster.Adjust);
            Rebuilt?.Invoke();
        }
    }

    private void PickSelectedIconFile()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            _tab.SelectedIcon = ImageTool.MakeIcon(file);
            Rebuilt?.Invoke();
        }
    }
}
