using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class IconPicker : PickerWindow
{
    public IconPicker(Snapshot snapshot, SptInstall install)
        : base("Pick a store icon", 620, 460)
    {
        WrapPanel grid = new WrapPanel();
        ScrollViewer scroll = new ScrollViewer();
        scroll.Margin = new Thickness(0, 8, 0, 0);
        scroll.Content = grid;
        Root.Children.Add(scroll);
        HideSearch();

        HashSet<string> seen = new HashSet<string>();
        List<Border> tiles = new List<Border>();
        foreach (TabEntry tab in snapshot.Tabs)
        {
            string? file = install.FindStoreImage(tab.IconUrl);
            if (file == null || tab.AddonId != null || tab.HiddenUntilFilled || !seen.Add(tab.IconUrl))
            {
                continue;
            }

            Border tile = new Border();
            tile.Width = 84;
            tile.Height = 84;
            tile.Margin = new Thickness(0, 0, 8, 8);
            tile.Background = Ui.Brush("PanelBrush");
            tile.BorderBrush = Ui.Brush("LineBrush");
            tile.BorderThickness = new Thickness(2);
            tile.Cursor = Cursors.Hand;
            Ui.BrightenOnHover(tile);
            tile.ToolTip = "Used by " + tab.Name;
            Image image = new Image();
            image.Width = 40;
            image.Height = 40;
            image.Source = ImageTool.TryRead(file);
            tile.Child = image;
            tile.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                foreach (Border other in tiles)
                {
                    other.BorderBrush = Ui.Brush("LineBrush");
                }
                tile.BorderBrush = Ui.Brush("GoldBrush");
                Picked = tab;
                if (e.ClickCount == 2)
                {
                    Accept();
                }
            };
            tiles.Add(tile);
            grid.Children.Add(tile);
        }
        Count.Text = tiles.Count + " icons";
    }

    public TabEntry? Picked { get; private set; }

    protected override void Accept()
    {
        if (Picked != null)
        {
            DialogResult = true;
        }
    }
}
