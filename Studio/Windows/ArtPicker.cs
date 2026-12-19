using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class ArtPicker : PickerWindow
{
    private const int MostShown = 120;

    private readonly List<ExportedArt> _exports;
    private readonly HashSet<string> _wanted;
    private readonly WrapPanel _grid = new WrapPanel();
    private Border? _selected;

    public ArtPicker(List<ExportedArt> exports, HashSet<string> wantedItems)
        : base("Pick card art", 960, 720)
    {
        _exports = exports;
        _wanted = wantedItems;
        ScrollViewer scroll = new ScrollViewer();
        scroll.Margin = new Thickness(0, 8, 0, 0);
        scroll.Content = _grid;
        Root.Children.Add(scroll);
        Search.TextChanged += delegate
        {
            Fill();
        };
        Fill();
    }

    public ExportedArt? Picked { get; private set; }

    private void Fill()
    {
        _grid.Children.Clear();
        Picked = null;
        _selected = null;
        string[] words = Words();
        List<ExportedArt> shown = new List<ExportedArt>();
        foreach (ExportedArt art in _exports)
        {
            if (_wanted.Contains(art.ItemId) && Matches(words, art.ItemName + " " + art.Shape + " " + art.ItemId))
            {
                shown.Add(art);
            }
        }
        foreach (ExportedArt art in _exports)
        {
            if (!_wanted.Contains(art.ItemId) && Matches(words, art.ItemName + " " + art.Shape + " " + art.ItemId))
            {
                shown.Add(art);
            }
        }

        for (int i = 0; i < shown.Count && i < MostShown; i++)
        {
            _grid.Children.Add(MakeTile(shown[i]));
        }
        Count.Text =
            shown.Count > MostShown
                ? "First " + MostShown + " of " + shown.Count + ". Search to see the rest."
                : shown.Count + " pictures. This card's items come first.";
    }

    private Border MakeTile(ExportedArt art)
    {
        Border tile = new Border();
        tile.Width = 170;
        tile.Margin = new Thickness(0, 0, 8, 8);
        tile.Background = Ui.Brush("PanelBrush");
        tile.BorderBrush = Ui.Brush("LineBrush");
        tile.BorderThickness = new Thickness(2);
        tile.Cursor = Cursors.Hand;
        Ui.BrightenOnHover(tile);
        StackPanel content = new StackPanel();
        Image image = new Image();
        image.Height = 100;
        image.Source = ImageTool.TryRead(art.File, 240);
        content.Children.Add(image);
        TextBlock name = new TextBlock();
        name.Text = art.ItemName + " (" + art.Shape + ")";
        name.ToolTip = name.Text;
        name.FontSize = 11;
        name.Margin = new Thickness(6);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        content.Children.Add(name);
        tile.Child = content;
        tile.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
        {
            if (_selected != null)
            {
                _selected.BorderBrush = Ui.Brush("LineBrush");
            }
            _selected = tile;
            tile.BorderBrush = Ui.Brush("GoldBrush");
            Picked = art;
            if (e.ClickCount == 2)
            {
                Accept();
            }
        };
        return tile;
    }

    protected override void Accept()
    {
        if (Picked != null)
        {
            DialogResult = true;
        }
    }
}
