using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    public string IdsToCopy()
    {
        return TextToCopy(false);
    }

    private void OnPicturesMade(Dictionary<string, string> pictures)
    {
        _madePicture = true;
        foreach (KeyValuePair<string, string> picture in pictures)
        {
            _art.Set(picture.Key, picture.Value);
        }
        ShowDetails();
    }

    private void ShowDetails()
    {
        _details.Children.Clear();
        _studio.Select(Selected());
        if (_list.SelectedItems.Count == 0)
        {
            AddLine("Select an item to see its details.", "DimBrush");
            return;
        }

        if (_list.SelectedItems.Count > 1)
        {
            AddLine(_list.SelectedItems.Count + " selected", "TextBrush");
            AddCopyButtons();
            return;
        }

        LibraryEntry entry = (LibraryEntry)_list.SelectedItem;
        string? file = _art.Find(entry.Id) ?? _art.Find(entry.PictureId);
        if (file != null)
        {
            Image picture = new Image();
            picture.Source = ImageTool.TryRead(file, 560);
            picture.MaxHeight = 280;
            picture.Margin = new Thickness(0, 0, 0, 10);
            _details.Children.Add(picture);
        }

        TextBlock name = AddLine(entry.Name, "TextBrush");
        name.FontSize = 17;
        AddDetail("Id", entry.Id);
        AddCopyButtons();
        AddDetail("Short name", entry.ShortName);
        AddDetail("Type", entry.Type);
        AddDetail("Category", entry.Category);
        AddDetail("Mod", entry.Mod == LibraryEntry.Searching ? "Looking..." : entry.Mod);
        if (entry.PossibleMods.Count > 1)
        {
            AddLine("Found in several mods: " + string.Join(", ", entry.PossibleMods), "DimBrush");
        }
        if (entry.Price > 0)
        {
            AddDetail("Roubles", entry.Price.ToString("N0", CultureInfo.InvariantCulture));
        }

        WrapPanel more = Ui.Buttons(_details);
        if (ModsKnown)
        {
            Ui.Button(
                more,
                "Show this mod",
                delegate
                {
                    ShowOnly("", "", entry.Mod);
                }
            );
        }
        if (entry.Category.Length > 0)
        {
            Ui.Button(
                more,
                "Show this category",
                delegate
                {
                    ShowOnly("", entry.Category, "");
                }
            );
        }
        if (file == null)
        {
            AddLine("No picture yet.", "DimBrush");
        }
    }

    private void AddCopyButtons()
    {
        WrapPanel buttons = Ui.Buttons(_details);
        Ui.GoldButton(
            buttons,
            "Copy id",
            delegate
            {
                Copy(false);
            },
            "Ctrl+C does the same"
        );
        Ui.Button(
            buttons,
            "Copy name",
            delegate
            {
                Copy(true);
            }
        );
    }

    private TextBlock AddLine(string text, string brush)
    {
        TextBlock line = new TextBlock();
        line.Text = text;
        line.Foreground = Ui.Brush(brush);
        line.TextWrapping = TextWrapping.Wrap;
        line.Margin = new Thickness(0, 4, 0, 4);
        _details.Children.Add(line);
        return line;
    }

    private void AddDetail(string label, string value)
    {
        if (value.Length == 0)
        {
            return;
        }

        DockPanel row = new DockPanel();
        row.Margin = new Thickness(0, 6, 0, 0);
        TextBlock key = new TextBlock();
        key.Text = label;
        key.Foreground = Ui.Brush("DimBrush");
        key.Width = label == "Id" ? 30 : 94;
        key.TextWrapping = TextWrapping.Wrap;
        row.Children.Add(key);
        TextBox box = new TextBox();
        box.Text = value;
        box.IsReadOnly = true;
        box.TextWrapping = TextWrapping.Wrap;
        box.BorderThickness = new Thickness(0);
        box.Padding = new Thickness(0);
        box.MinHeight = 0;
        box.VerticalContentAlignment = VerticalAlignment.Top;
        box.Background = System.Windows.Media.Brushes.Transparent;
        row.Children.Add(box);
        _details.Children.Add(row);
    }

    private string TextToCopy(bool names)
    {
        HashSet<string> selected = new HashSet<string>();
        foreach (LibraryEntry entry in _list.SelectedItems)
        {
            selected.Add(entry.Id);
        }

        List<string> lines = new List<string>();
        foreach (LibraryEntry entry in _list.Items)
        {
            if (selected.Contains(entry.Id))
            {
                lines.Add(names ? entry.Name : entry.Id);
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private void Copy(bool names)
    {
        string text = TextToCopy(names);
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
            int count = _list.SelectedItems.Count;
            string copied = count == 1 ? "Copied " + text : "Copied " + count + (names ? " names" : " ids");
            _status.Text = copied + (names || _picking ? "" : ". Select a card and press Ctrl+V to add " + (count == 1 ? "it." : "them."));
        }
        catch (COMException)
        {
            _status.Text = "Another program is using the clipboard. Try again.";
        }
    }
}
