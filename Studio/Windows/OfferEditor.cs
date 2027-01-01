using System.Globalization;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private readonly Window _owner;
    private readonly Panel _panel;
    private readonly TabProject _project;
    private readonly TabModel _tab;
    private readonly OfferModel _offer;
    private readonly Snapshot _snapshot;
    private readonly SptInstall _install;
    private readonly StackPanel _pictures = new StackPanel();
    private readonly StackPanel _rewards = new StackPanel();
    private readonly StackPanel _locks = new StackPanel();

    public OfferEditor(Window owner, Panel panel, TabProject project, TabModel tab, OfferModel offer, Snapshot snapshot, SptInstall install)
    {
        _owner = owner;
        _panel = panel;
        _project = project;
        _tab = tab;
        _offer = offer;
        _snapshot = snapshot;
        _install = install;
    }

    public event Action? CardChanged;
    public event Action? Edited;
    public event Action? Rebuilt;
    public event Action? PasteAsked;

    public void ShowLook()
    {
        if (_offer.Linked)
        {
            ShowLinkedLook();
            return;
        }

        Ui.TextField(
            _panel,
            "Name",
            _offer.Name,
            delegate(string text)
            {
                _offer.Name = text;
                CardChanged?.Invoke();
            }
        );
        Grid texts = Ui.Pair(_panel);
        Ui.TextField(
            Ui.Side(texts, false),
            "Text under the name",
            _offer.Subtitle,
            delegate(string text)
            {
                _offer.Subtitle = text;
                CardChanged?.Invoke();
            }
        );
        Ui.TextField(
            Ui.Side(texts, true),
            "Label (optional)",
            _offer.Badge,
            delegate(string text)
            {
                _offer.Badge = text;
                CardChanged?.Invoke();
            }
        ).ToolTip = "A small ribbon on the card, for example 'New season'";

        Grid prices = Ui.Pair(_panel);
        TextBox price = Ui.NumberField(
            Ui.Side(prices, false),
            "Price (TC)",
            _offer.Price,
            1,
            delegate(int number)
            {
                _offer.Price = number;
                CardChanged?.Invoke();
            }
        );
        price.FontSize = 18;
        price.Foreground = Ui.Brush("GoldBrush");
        TextBox before = Ui.NumberField(
            Ui.Side(prices, true),
            "Before sale (TC)",
            _offer.OldPrice,
            0,
            delegate(int number)
            {
                _offer.OldPrice = number;
                CardChanged?.Invoke();
            }
        );
        before.FontSize = 18;
        before.ToolTip = "Set to 0 for no sale.";
        AddPriceHint();
        Ui.Toggle(
            _panel,
            "Allow random sales",
            _offer.RandomSale,
            delegate(bool on)
            {
                _offer.RandomSale = on;
                Edited?.Invoke();
            },
            "On: the store can pick this card for its Daily Deals and lower the price for a day. Off: the store never touches the price"
        );

        Grid looks = Ui.Pair(_panel);
        AddShapes(Ui.Side(looks, false));
        List<KeyValuePair<string, string>> tags = new List<KeyValuePair<string, string>>();
        tags.Add(new KeyValuePair<string, string>("", "None"));
        foreach (string tag in new string[] { "NEW", "SALE", "HOT", "LIMITED" })
        {
            tags.Add(new KeyValuePair<string, string>(tag, tag.Substring(0, 1) + tag.Substring(1).ToLowerInvariant()));
        }
        if (_offer.Tag.Length > 0 && !IsIn(tags, _offer.Tag))
        {
            tags.Add(new KeyValuePair<string, string>(_offer.Tag, _offer.Tag));
        }
        Ui.Choice(
            Ui.Side(looks, true),
            "Corner tag",
            tags,
            _offer.Tag,
            delegate(string tag)
            {
                _offer.Tag = tag;
                CardChanged?.Invoke();
            }
        );

        Ui.Toggle(_panel, "Group card", _offer.IsGroup, SetGroup, "A card with several things in it, like Full Outfits");
        Ui.Toggle(
            _panel,
            "Can be bought again",
            _offer.Countable,
            delegate(bool on)
            {
                _offer.Countable = on;
                CardChanged?.Invoke();
            },
            "Off: once per profile, then it shows 'Received'"
        );

        Ui.Heading(_panel, "Pictures");
        _panel.Children.Add(_pictures);
        ShowPictures();

        Ui.Choice(
            _panel,
            "Product page shading (the dark fade over the big picture)",
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("", "Normal"),
                new KeyValuePair<string, string>("light", "Light"),
                new KeyValuePair<string, string>("off", "Off"),
            },
            _offer.ProductTint,
            delegate(string picked)
            {
                _offer.ProductTint = picked;
                CardChanged?.Invoke();
            }
        );

        Ui.Heading(_panel, "Description");
        Ui.TextField(
            _panel,
            "Shown on the product page",
            _offer.Description,
            delegate(string text)
            {
                _offer.Description = text;
                CardChanged?.Invoke();
            },
            true
        );
        Ui.Label(_panel, "Card id: " + _offer.Id);
        string cardId = _offer.Id;
        Ui.Button(
            _panel,
            "Copy card id",
            delegate()
            {
                System.Windows.Clipboard.SetText(cardId);
            },
            "For mods that use the API"
        );
    }

    private static bool IsIn(List<KeyValuePair<string, string>> options, string key)
    {
        foreach (KeyValuePair<string, string> option in options)
        {
            if (option.Key == key)
            {
                return true;
            }
        }

        return false;
    }

    private void SetGroup(bool on)
    {
        _offer.IsGroup = on;
        OfferTools.SyncParts(_offer, _project, _snapshot);
        if (on && _offer.Ratio == "1:1")
        {
            _offer.Ratio = "1:2";
            if (!_tab.IsFree(_offer, _offer.X, _offer.Y))
            {
                _tab.PlaceInFirstGap(_offer);
            }
            RefitCard();
        }
        Rebuilt?.Invoke();
    }

    private void ShowLinkedLook()
    {
        if (_offer.Source == null)
        {
            Ui.Label(_panel, "Linked offer. Edit the original to change its contents.");
            return;
        }

        TabModel? home = _project.FindTabOf(_offer.Source);
        Ui.Label(
            _panel,
            "This is a second card for '"
                + _offer.Source.Name
                + "'"
                + (home != null ? " in " + home.ShownName(_snapshot) : "")
                + ". It has the same name, price and contents. Size and picture can differ."
        );
        AddShapes(_panel);
        Ui.Heading(_panel, "Pictures");
        _panel.Children.Add(_pictures);
        ShowPictures();
    }

    private void AddPriceHint()
    {
        double roubles = 0;
        foreach (ItemLine line in _offer.Items)
        {
            roubles += (_snapshot.FindItem(line.Tpl)?.Price ?? 0) * line.Count;
        }
        foreach (TreeLine tree in _offer.Trees)
        {
            foreach (JsonNode? part in tree.Items)
            {
                roubles += _snapshot.FindItem(ItemTrees.TplOf(part))?.Price ?? 0;
            }
        }

        int separately = 0;
        foreach (PartLine part in _offer.Parts)
        {
            separately += CardOf(part)?.Price ?? 0;
        }
        if (separately > 0)
        {
            Ui.Label(_panel, "Sold separately: " + separately.ToString("N0", CultureInfo.InvariantCulture) + " TC");
        }

        if (roubles > 0)
        {
            int suggested = (int)Math.Max(1, Math.Round(roubles / 1000));
            Ui.Label(
                _panel,
                "Worth about "
                    + roubles.ToString("N0", CultureInfo.InvariantCulture)
                    + " roubles in the handbook. At the store's rate that's "
                    + suggested.ToString("N0", CultureInfo.InvariantCulture)
                    + " TC."
            );
        }
    }

    private void AddShapes(Panel into)
    {
        Ui.Label(into, "Card size");
        ComboBox shapes = new ComboBox();
        foreach (CardShape shape in CardShape.All)
        {
            ComboBoxItem item = new ComboBoxItem { Content = shape.Name, Tag = shape.Ratio };
            shapes.Items.Add(item);
            if (shape.Ratio == _offer.Ratio)
            {
                shapes.SelectedItem = item;
            }
        }

        shapes.SelectionChanged += delegate
        {
            string? ratio = (shapes.SelectedItem as ComboBoxItem)?.Tag as string;
            if (ratio == null || ratio == _offer.Ratio)
            {
                return;
            }

            _offer.Ratio = ratio;
            if (!_tab.IsFree(_offer, _offer.X, _offer.Y))
            {
                _tab.PlaceInFirstGap(_offer);
            }
            RefitCard();
            PicturesChanged();
        };
        shapes.HorizontalAlignment = HorizontalAlignment.Stretch;
        into.Children.Add(shapes);
    }
}
