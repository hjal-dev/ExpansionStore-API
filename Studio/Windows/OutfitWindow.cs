using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class OutfitWindow : FormWindow
{
    private readonly Snapshot _snapshot;
    private readonly StoreArt? _art;

    public OutfitWindow(Snapshot snapshot, StoreArt? art, TabProject project, TabModel tab)
        : base("Add an outfit", "Add to the tab", 640, 760)
    {
        _snapshot = snapshot;
        _art = art;
        Ui.Label(
            Form,
            "Makes one group card for the whole outfit, plus a card each for the top and the bottom, the way Apparel does it. You can change everything afterwards."
        );
        AddPart("Top", "Uppers", Set.Top);
        AddPart("Bottom", "Lowers", Set.Bottom);

        Ui.Heading(Form, "Whole outfit");
        Grid names = Ui.Pair(Form);
        Ui.TextField(
            Ui.Side(names, false),
            "Name",
            Set.Name,
            delegate(string text)
            {
                Set.Name = text;
            }
        );
        Ui.NumberField(
            Ui.Side(names, true),
            "Price in TarCoins",
            Set.Price,
            1,
            delegate(int number)
            {
                Set.Price = number;
            }
        );

        List<KeyValuePair<string, string>> sizes = new List<KeyValuePair<string, string>>();
        sizes.Add(new KeyValuePair<string, string>("2:1", "Tall, like Full Outfits"));
        sizes.Add(new KeyValuePair<string, string>("1:2", "Wide, like Themed Bundles"));
        sizes.Add(new KeyValuePair<string, string>("2:2", "Big square"));
        sizes.Add(new KeyValuePair<string, string>("1:4", "Banner across the whole page"));
        Ui.Choice(
            Form,
            "Card size",
            sizes,
            Set.Ratio,
            delegate(string ratio)
            {
                Set.Ratio = ratio;
            }
        );
        AddPicture(
            Form,
            "Outfit picture",
            delegate(string file)
            {
                Set.Picture = file;
            }
        );
        Ui.Toggle(
            Form,
            "Put the outfit at the top of the tab",
            Set.First,
            delegate(bool on)
            {
                Set.First = on;
            }
        );

        Ui.Heading(Form, "Where the single cards go");
        List<KeyValuePair<string, string>> places = new List<KeyValuePair<string, string>>();
        places.Add(new KeyValuePair<string, string>("", "In the same tab"));
        foreach (TabModel other in project.SortedTabs())
        {
            if (other != tab && other.PageId != null)
            {
                places.Add(new KeyValuePair<string, string>(other.Id, "In my tab " + other.Name));
            }
        }
        if (snapshot.FindTab(OutfitSet.UppersTab)?.OpenForCards == true && snapshot.FindTab(OutfitSet.LowersTab)?.OpenForCards == true)
        {
            places.Add(new KeyValuePair<string, string>(OutfitSet.StorePlace, "In the store's Uppers and Lowers"));
        }
        Ui.Choice(
            Form,
            "Top and bottom cards",
            places,
            "",
            delegate(string place)
            {
                Set.SinglesPlace = place;
            }
        );
    }

    public OutfitSet Set { get; } = new OutfitSet();

    private void AddPart(string title, string group, OutfitPart part)
    {
        Ui.Heading(Form, title);
        Button pick = new Button();
        pick.Content = "Pick the " + title.ToLowerInvariant() + "...";
        pick.HorizontalAlignment = HorizontalAlignment.Stretch;
        pick.HorizontalContentAlignment = HorizontalAlignment.Left;
        Form.Children.Add(pick);

        Grid pair = Ui.Pair(Form);
        TextBox name = Ui.TextField(
            Ui.Side(pair, false),
            "Name on its card",
            part.Name,
            delegate(string text)
            {
                part.Name = text;
            }
        );
        Ui.NumberField(
            Ui.Side(pair, true),
            "Price in TarCoins",
            part.Price,
            1,
            delegate(int number)
            {
                part.Price = number;
            }
        );
        AddPicture(
            Form,
            title + " picture",
            delegate(string file)
            {
                part.Picture = file;
            }
        );
        Ui.Toggle(
            Form,
            "Also sell it on its own",
            part.SoldAlone,
            delegate(bool on)
            {
                part.SoldAlone = on;
            }
        );

        pick.Click += delegate
        {
            List<PickRow> rows = new List<PickRow>();
            foreach (CustomizationEntry entry in _snapshot.Customizations)
            {
                if (entry.Group == group)
                {
                    rows.Add(
                        new PickRow
                        {
                            Id = entry.Id,
                            Name = entry.Name,
                            Group = entry.Side,
                            Note = entry.Modded ? "From a mod" : "",
                            Tag = entry,
                        }
                    );
                }
            }

            ListPicker picker = new ListPicker("Pick the " + title.ToLowerInvariant(), rows, _art);
            picker.Owner = this;
            if (picker.ShowDialog() == true)
            {
                part.Suite = (CustomizationEntry)picker.Picked[0].Tag!;
                pick.Content = part.Suite.Name + "  (" + part.Suite.Side + ")";
                name.Text = part.Suite.Name;
            }
        };
    }

    public static bool SameSide(CustomizationEntry top, CustomizationEntry bottom)
    {
        if (top.Side.Length == 0 || bottom.Side.Length == 0)
        {
            return true;
        }

        foreach (string side in new string[] { "Usec", "Bear" })
        {
            if (top.Side.Contains(side) && bottom.Side.Contains(side))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddPicture(Panel into, string label, Action<string> picked)
    {
        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Horizontal;
        row.Margin = new Thickness(0, 10, 0, 0);
        Image image = new Image();
        image.Width = 48;
        image.Height = 48;
        image.Margin = new Thickness(0, 0, 10, 0);
        image.Visibility = Visibility.Collapsed;
        row.Children.Add(image);
        Ui.Button(
            row,
            label + " (optional)",
            delegate
            {
                string? file = MainWindow.AskForPicture();
                if (file != null)
                {
                    image.Source = ImageTool.TryRead(file, 120);
                    image.Visibility = Visibility.Visible;
                    picked(file);
                }
            }
        );
        into.Children.Add(row);
    }

    protected override string? Problem()
    {
        if (Set.Top.Suite == null || Set.Bottom.Suite == null)
        {
            return "Pick both a top and a bottom. For just one of them, use a single card instead.";
        }
        if (!SameSide(Set.Top.Suite, Set.Bottom.Suite))
        {
            return "The top is for "
                + Set.Top.Suite.Side
                + " and the bottom for "
                + Set.Bottom.Suite.Side
                + ". Pick two for the same side.";
        }

        return string.IsNullOrWhiteSpace(Set.Name) ? "Give the outfit a name." : null;
    }
}
