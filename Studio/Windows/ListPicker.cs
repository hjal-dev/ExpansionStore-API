using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class PickRow
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Group { get; set; } = "";
    public string Note { get; set; } = "";
    public object? Tag { get; set; }
}

public class ListPicker : PickerWindow
{
    private readonly List<PickRow> _rows;
    private readonly ListView _list = new ListView();
    private readonly ComboBox _groups = new ComboBox();
    private readonly Image _preview = new Image();
    private readonly TextBlock _previewNote = new TextBlock();

    public ListPicker(string title, List<PickRow> rows, StoreArt? art = null)
        : base(title, art == null ? 760 : 1060, 640)
    {
        _rows = rows;
        _rows.Sort(
            delegate(PickRow a, PickRow b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            }
        );

        SortedSet<string> groups = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PickRow row in rows)
        {
            if (row.Group.Length > 0)
            {
                groups.Add(row.Group);
            }
        }

        GridView view = new GridView();
        view.Columns.Add(Column("Name", "Name", 330));
        if (groups.Count > 0)
        {
            view.Columns.Add(Column("Kind", "Group", 170));
            view.Columns.Add(Column("", "Note", 170));

            _groups.Margin = new Thickness(0, 8, 0, 0);
            _groups.Items.Add("All kinds");
            foreach (string group in groups)
            {
                _groups.Items.Add(group);
            }
            _groups.SelectedIndex = 0;
            _groups.SelectionChanged += delegate
            {
                Fill();
            };
            DockPanel.SetDock(_groups, Dock.Top);
            Root.Children.Add(_groups);
        }
        else
        {
            view.Columns.Add(Column("Id", "Id", 260));
        }

        if (art != null)
        {
            StackPanel side = new StackPanel();
            side.Width = 280;
            side.Margin = new Thickness(14, 8, 0, 0);
            _preview.Height = 280;
            side.Children.Add(_preview);
            _previewNote.Foreground = Ui.Brush("DimBrush");
            _previewNote.TextWrapping = TextWrapping.Wrap;
            _previewNote.Margin = new Thickness(0, 8, 0, 0);
            _previewNote.Text = "Nothing selected.";
            side.Children.Add(_previewNote);
            DockPanel.SetDock(side, Dock.Right);
            Root.Children.Add(side);
            _list.SelectionChanged += delegate
            {
                PickRow? row = _list.SelectedItem as PickRow;
                string? file = row == null ? null : art.Find(row.Id);
                _preview.Source = ImageTool.TryRead(file, 560);
                _previewNote.Text = row == null ? "Nothing selected." : row.Name + (file == null ? "\nNo picture." : "");
            };
        }

        _list.View = view;
        _list.Margin = new Thickness(0, 8, 0, 0);
        _list.SelectionMode = SelectionMode.Extended;
        _list.MouseDoubleClick += delegate
        {
            Accept();
        };
        Root.Children.Add(_list);
        Search.TextChanged += delegate
        {
            Fill();
        };
        Fill();
    }

    public List<PickRow> Picked { get; } = new List<PickRow>();

    private void Fill()
    {
        string[] words = Words();
        string? group = _groups.SelectedIndex > 0 ? _groups.SelectedItem as string : null;
        List<PickRow> shown = new List<PickRow>();
        foreach (PickRow row in _rows)
        {
            if ((group == null || row.Group == group) && Matches(words, row.Name + " " + row.Id + " " + row.Note))
            {
                shown.Add(row);
            }
        }

        _list.ItemsSource = shown;
        Count.Text = shown.Count + " shown. Hold Ctrl to pick several.";
    }

    protected override void Accept()
    {
        foreach (object? selected in _list.SelectedItems)
        {
            if (selected is PickRow row)
            {
                Picked.Add(row);
            }
        }

        if (Picked.Count > 0)
        {
            DialogResult = true;
        }
    }
}
