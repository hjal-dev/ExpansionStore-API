using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class PictureSize
{
    public PictureSize(string name, int width, int height)
    {
        Name = name;
        Width = width;
        Height = height;
    }

    public string Name { get; }
    public int Width { get; }
    public int Height { get; }

    public static PictureSize[] All { get; } =
        {
            new PictureSize("Cut to the item", 0, 0),
            new PictureSize("1080p (1920 x 1080)", 1920, 1080),
            new PictureSize("1440p (2560 x 1440)", 2560, 1440),
            new PictureSize("2160p / 4K (3840 x 2160)", 3840, 2160),
        };
}

public static class PictureOptions
{
    public const int SmallestScale = 10;
    public const int BiggestScale = 200;

    public static PictureSize Size { get; set; } = PictureSize.All[0];

    public static int Scale { get; set; } = 90;

    public static bool WholePerson { get; set; }

    public static bool GearOnly { get; set; }

    public static string ShowFor(LibraryEntry entry)
    {
        if (entry.Type == ItemLibrary.MyKits)
        {
            return GearOnly ? PoseView.Gear : PoseView.Person;
        }
        if (entry.Type == ItemLibrary.Clothing)
        {
            return WholePerson ? PoseView.Person : PoseView.Piece;
        }

        return "";
    }

    public static ComboBox AddSizes(Panel into, Action changed)
    {
        ComboBox box = new ComboBox();
        box.HorizontalAlignment = HorizontalAlignment.Stretch;
        box.ToolTip = "The background is transparent";
        foreach (PictureSize size in PictureSize.All)
        {
            box.Items.Add(new ComboBoxItem { Content = size.Name, Tag = size });
        }
        box.SelectedIndex = Array.IndexOf(PictureSize.All, Size);
        box.SelectionChanged += delegate
        {
            if ((box.SelectedItem as ComboBoxItem)?.Tag is PictureSize picked)
            {
                Size = picked;
                changed();
            }
        };
        into.Children.Add(box);
        return box;
    }

    public static CheckBox AddShow(Panel into, LibraryEntry entry, Action changed)
    {
        if (entry.Type == ItemLibrary.MyKits)
        {
            return Ui.Toggle(
                into,
                "Only the gear, no body",
                GearOnly,
                delegate(bool value)
                {
                    GearOnly = value;
                    changed();
                }
            );
        }

        return Ui.Toggle(
            into,
            "Show it on my character",
            WholePerson,
            delegate(bool value)
            {
                WholePerson = value;
                changed();
            },
            "Off: only the clothing"
        );
    }
}
