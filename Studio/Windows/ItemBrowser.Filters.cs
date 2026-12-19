using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    private StackPanel BuildFilters()
    {
        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Horizontal;
        row.Margin = new Thickness(0, 8, 0, 8);
        AddFilter(row, "Type", _types, 150);
        AddFilter(row, "Mod", _mods, 175);
        if (_browserSettings != null)
        {
            _manageMods = Ui.Button(row, "Manage mods", ManageMods, "Choose which sources appear in Items");
            _manageMods.Margin = new Thickness(0, 0, 6, 0);
            _manageTypes = Ui.Button(row, "Manage types", ManageTypes);
            _manageTypes.Margin = new Thickness(0, 0, 6, 0);
            _manageCategories = Ui.Button(row, "Manage categories", ManageCategories);
            _manageCategories.Margin = new Thickness(0, 0, 12, 0);
        }
        _unused.Content = "Quest and unused items";
        _unused.VerticalAlignment = VerticalAlignment.Center;
        _unused.Click += delegate
        {
            FillFilters();
            Fill();
        };
        row.Children.Add(_unused);
        return row;
    }

    private void AddFilter(StackPanel row, string label, ComboBox box, double width)
    {
        TextBlock name = new TextBlock();
        name.Text = label;
        name.Foreground = Ui.Brush("DimBrush");
        name.VerticalAlignment = VerticalAlignment.Center;
        name.Margin = new Thickness(0, 0, 8, 0);
        row.Children.Add(name);
        box.Width = width;
        box.Margin = new Thickness(0, 0, 18, 0);
        box.SelectionChanged += delegate
        {
            if (_quiet)
            {
                return;
            }
            if (box == _types)
            {
                FillFilters();
            }
            Fill();
        };
        row.Children.Add(box);
    }

    private void ClearAll()
    {
        _popup.IsOpen = false;
        _pause.Stop();
        _quiet = true;
        _search.Text = "";
        _types.SelectedIndex = 0;
        _category = "";
        _mods.SelectedIndex = 0;
        _quiet = false;
        FillFilters();
        ChooseCategory("");
        Fill();
    }

    private static string Chosen(ComboBox box)
    {
        return (box.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
    }

    private static void Choose(ComboBox box, string value)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if ((string)item.Tag == value)
            {
                box.SelectedItem = item;
                return;
            }
        }
    }

    private void FillFilters(bool rebuildTypes = false)
    {
        bool unused = _unused.IsChecked == true;
        string type = Chosen(_types);
        bool wasQuiet = _quiet;
        _quiet = true;
        if (_types.Items.Count == 0 || rebuildTypes)
        {
            _types.Items.Clear();
            AddOption(_types, "Everything", "");
            foreach (string name in ItemLibrary.Types)
            {
                if (!_library.HiddenTypes.Contains(name))
                {
                    AddOption(_types, name, name);
                }
            }
            _types.SelectedIndex = 0;
            Choose(_types, type);
            type = Chosen(_types);
        }

        _modCounts = _library.CountMods(type, unused);
        _categoryCounts = _library.CountCategories(type, unused);
        FillTree(type, unused);
        string allSources = _library.HiddenSources.Count > 0 ? "Visible sources" : "Tarkov and all mods";
        FillOptions(_mods, ModsKnown ? allSources : "Finding mods...", _modCounts);
        if (_manageMods != null)
        {
            _manageMods.IsEnabled = ModsKnown;
            _manageMods.Content = _library.HiddenSources.Count == 0 ? "Manage mods" : "Manage mods (" + _library.HiddenSources.Count + ")";
        }
        _mods.IsEnabled = ModsKnown;
        _quiet = wasQuiet;
    }

    private static void FillOptions(ComboBox box, string all, SortedDictionary<string, int> counts)
    {
        string current = Chosen(box);
        box.Items.Clear();
        AddOption(box, all, "");
        if (counts.TryGetValue(LibraryEntry.Tarkov, out int tarkov))
        {
            AddOption(box, WithCount(LibraryEntry.Tarkov, tarkov), LibraryEntry.Tarkov);
        }
        foreach (KeyValuePair<string, int> count in counts)
        {
            if (count.Key != LibraryEntry.Tarkov)
            {
                AddOption(box, WithCount(count.Key, count.Value), count.Key);
            }
        }
        box.SelectedIndex = 0;
        Choose(box, current);
    }

    private static string WithCount(string name, int count)
    {
        return name + " (" + count.ToString("N0", CultureInfo.InvariantCulture) + ")";
    }

    private static void AddOption(ComboBox box, string label, string value)
    {
        box.Items.Add(new ComboBoxItem { Content = label, Tag = value });
    }
}
