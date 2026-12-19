using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    public void Pick(Suggestion suggestion)
    {
        _popup.IsOpen = false;
        _quiet = true;
        if (suggestion.Entry != null)
        {
            _search.Text = suggestion.Text;
        }
        else
        {
            _search.Text = "";
            if (suggestion.Kind == "Mod")
            {
                Choose(_mods, suggestion.Text);
            }
            else
            {
                ChooseCategory(suggestion.Text);
            }
        }
        _quiet = false;

        _pause.Stop();
        _search.CaretIndex = _search.Text.Length;
        Fill();
        if (suggestion.Entry != null)
        {
            _list.SelectedItem = suggestion.Entry;
            _list.ScrollIntoView(suggestion.Entry);
        }
    }

    private DockPanel BuildSearch()
    {
        DockPanel row = new DockPanel();
        _guideButton.Content = "Guide";
        _guideButton.Margin = new Thickness(8, 0, 0, 0);
        _guideButton.ToolTip = "How to make a picture";
        _guideButton.Click += delegate
        {
            ToggleGuide();
        };
        Place(row, _guideButton, Dock.Right);
        Button clear = new Button();
        clear.Content = "Clear";
        clear.Margin = new Thickness(8, 0, 0, 0);
        clear.ToolTip = "Clears the search and filters";
        clear.Click += delegate
        {
            ClearAll();
            _search.Focus();
        };
        Place(row, clear, Dock.Right);

        Grid field = new Grid();
        field.Children.Add(_search);
        TextBlock note = new TextBlock();
        note.Text = "Search items, IDs, mods or categories";
        note.Foreground = Ui.Brush("DimBrush");
        note.IsHitTestVisible = false;
        note.Margin = new Thickness(12, 0, 0, 0);
        note.VerticalAlignment = VerticalAlignment.Center;
        field.Children.Add(note);
        row.Children.Add(field);

        _search.TextChanged += delegate
        {
            note.Visibility = _search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (!_quiet)
            {
                _pause.Stop();
                _pause.Start();
            }
        };
        _search.PreviewKeyDown += OnSearchKey;
        _search.LostKeyboardFocus += delegate
        {
            if (!_suggestions.IsMouseOver)
            {
                _popup.IsOpen = false;
            }
        };

        _suggestions.ItemTemplate = SuggestionTemplate();
        _suggestions.Focusable = false;
        _suggestions.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _suggestions.Background = Ui.Brush("FieldBrush");
        _suggestions.Foreground = Ui.Brush("TextBrush");
        _suggestions.PreviewMouseLeftButtonUp += delegate
        {
            if (_suggestions.SelectedItem is Suggestion suggestion)
            {
                Pick(suggestion);
            }
        };

        Border frame = new Border();
        frame.Background = Ui.Brush("FieldBrush");
        frame.BorderBrush = Ui.Brush("GoldBrush");
        frame.BorderThickness = new Thickness(1);
        frame.Child = _suggestions;
        _popup.Child = frame;
        _popup.PlacementTarget = _search;
        _popup.Placement = PlacementMode.Bottom;
        _popup.SetBinding(WidthProperty, new Binding("ActualWidth") { Source = _search });
        return row;
    }

    private DataTemplate SuggestionTemplate()
    {
        FrameworkElementFactory note = new FrameworkElementFactory(typeof(TextBlock));
        note.SetBinding(TextBlock.TextProperty, new Binding("Note"));
        note.SetValue(TextBlock.ForegroundProperty, Ui.Brush("DimBrush"));
        note.SetValue(DockPanel.DockProperty, Dock.Right);
        note.SetValue(MarginProperty, new Thickness(16, 0, 4, 0));

        FrameworkElementFactory text = new FrameworkElementFactory(typeof(HighlightText));
        text.SetBinding(HighlightText.FullTextProperty, new Binding("Text"));
        text.SetBinding(HighlightText.SearchedProperty, new Binding("Text") { Source = _search });
        text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);

        FrameworkElementFactory row = new FrameworkElementFactory(typeof(DockPanel));
        row.AppendChild(note);
        row.AppendChild(text);
        return new DataTemplate { VisualTree = row };
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _popup.IsOpen)
        {
            _popup.IsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            if (_popup.IsOpen && _suggestions.SelectedItem is Suggestion suggestion)
            {
                Pick(suggestion);
            }
            else if (_picking)
            {
                AcceptPick();
            }
            _popup.IsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Down || e.Key == Key.Up)
        {
            MoveInList(e.Key == Key.Down ? 1 : -1);
            e.Handled = true;
        }
    }

    private void MoveInList(int step)
    {
        ListBox list = _popup.IsOpen ? _suggestions : _list;
        if (list.Items.Count == 0)
        {
            return;
        }

        list.SelectedIndex = Math.Clamp(list.SelectedIndex + step, 0, list.Items.Count - 1);
        list.ScrollIntoView(list.SelectedItem);
    }

    private void ShowSuggestions()
    {
        List<LibraryEntry> found = (List<LibraryEntry>)_list.ItemsSource;
        List<Suggestion> suggestions = ItemLibrary.Suggest(_search.Text, found, _modCounts, _categoryCounts, MostSuggestions);
        _suggestions.ItemsSource = suggestions;
        _popup.IsOpen = suggestions.Count > 0 && _search.IsKeyboardFocused;
    }
}
