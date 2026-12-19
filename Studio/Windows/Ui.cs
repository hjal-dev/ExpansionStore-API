using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExpansionStore.App.Windows;

public static class Ui
{
    public static ImageSource AppIcon()
    {
        return BitmapFrame.Create(new Uri("pack://application:,,,/ExpansionStore.Studio;component/app.ico"));
    }

    public static Brush Brush(string name)
    {
        return (Brush)Application.Current.FindResource(name);
    }

    public static void Section(Panel into, string text)
    {
        TextBlock caption = new TextBlock();
        caption.Text = text.ToUpperInvariant();
        caption.Style = (Style)Application.Current.FindResource("SectionTitle");
        caption.Margin = new Thickness(0, 0, 0, 10);
        into.Children.Add(caption);
    }

    public static void Heading(Panel into, string text)
    {
        TextBlock block = new TextBlock();
        block.Text = text;
        block.Style = (Style)Application.Current.FindResource("Heading");
        into.Children.Add(block);
    }

    public static void Label(Panel into, string text)
    {
        TextBlock block = new TextBlock();
        block.Text = text;
        block.Style = (Style)Application.Current.FindResource("Label");
        into.Children.Add(block);
    }

    public static TextBox TextField(Panel into, string label, string value, Action<string> changed, bool multiline = false)
    {
        Label(into, label);
        TextBox box = new TextBox();
        box.Text = value;
        if (multiline)
        {
            box.AcceptsReturn = true;
            box.TextWrapping = TextWrapping.Wrap;
            box.MinHeight = 64;
            box.MaxHeight = 150;
            box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
        box.TextChanged += delegate
        {
            changed(box.Text);
        };
        into.Children.Add(box);
        return box;
    }

    public static TextBox NumberBox(int value, int minimum, Action<int> changed)
    {
        TextBox box = new TextBox();
        box.Text = value.ToString(CultureInfo.InvariantCulture);
        box.TextChanged += delegate
        {
            bool valid =
                int.TryParse(box.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) && number >= minimum;
            box.BorderBrush = valid ? Brush("LineBrush") : Brush("ErrorBrush");
            if (valid)
            {
                changed(number);
            }
        };
        box.LostFocus += delegate
        {
            bool valid =
                int.TryParse(box.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) && number >= minimum;
            if (!valid)
            {
                box.Text = minimum.ToString(CultureInfo.InvariantCulture);
            }
        };
        return box;
    }

    public static TextBox NumberField(Panel into, string label, int value, int minimum, Action<int> changed)
    {
        Label(into, label);
        TextBox box = NumberBox(value, minimum, changed);
        into.Children.Add(box);
        return box;
    }

    public static CheckBox Toggle(Panel into, string label, bool value, Action<bool> changed, string? help = null)
    {
        CheckBox box = new CheckBox();
        box.Content = label;
        box.IsChecked = value;
        box.Margin = new Thickness(0, 6, 0, 0);
        box.ToolTip = help;
        box.Click += delegate
        {
            changed(box.IsChecked == true);
        };
        into.Children.Add(box);
        return box;
    }

    public static Button Button(Panel into, string label, Action click, string? help = null)
    {
        Button button = new Button();
        button.Content = label;
        button.ToolTip = help;
        button.Margin = new Thickness(0, 0, 6, 6);
        button.Click += delegate
        {
            click();
        };
        into.Children.Add(button);
        return button;
    }

    public static WrapPanel Buttons(Panel into)
    {
        WrapPanel panel = new WrapPanel();
        panel.Margin = new Thickness(0, 6, 0, 0);
        into.Children.Add(panel);
        return panel;
    }

    public static void Row(Panel into, string text, string? help, Action remove)
    {
        Row(into, text, help, null, null, remove);
    }

    public static StackPanel Box(Panel into)
    {
        StackPanel fields = new StackPanel();
        Border box = new Border();
        box.BorderBrush = Brush("LineBrush");
        box.BorderThickness = new Thickness(1);
        box.Padding = new Thickness(8, 4, 8, 8);
        box.Margin = new Thickness(0, 6, 0, 0);
        box.Child = fields;
        into.Children.Add(box);
        return fields;
    }

    public static void Row(Panel into, string text, string? help, int? count, Action<int>? countChanged, Action remove)
    {
        DockPanel row = new DockPanel();
        row.Margin = new Thickness(0, 2, 0, 2);

        Button delete = new Button();
        delete.Content = "x";
        delete.Padding = new Thickness(8, 2, 8, 3);
        delete.ToolTip = "Remove";
        delete.Click += delegate
        {
            remove();
        };
        DockPanel.SetDock(delete, Dock.Right);
        row.Children.Add(delete);

        if (count.HasValue && countChanged != null)
        {
            TextBox box = NumberBox(count.Value, 1, countChanged);
            box.Width = 74;
            box.Margin = new Thickness(6, 0, 6, 0);
            DockPanel.SetDock(box, Dock.Right);
            row.Children.Add(box);
        }

        TextBlock name = new TextBlock();
        name.Text = text;
        name.ToolTip = help ?? text;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(name);
        into.Children.Add(row);
    }

    public static Button GoldButton(Panel into, string label, Action click, string? help = null)
    {
        Button button = Button(into, label, click, help);
        button.Style = (Style)Application.Current.FindResource("GoldButton");
        return button;
    }

    public static ComboBox Choice(
        Panel into,
        string label,
        List<KeyValuePair<string, string>> options,
        string current,
        Action<string> changed
    )
    {
        Label(into, label);
        ComboBox box = new ComboBox();
        box.HorizontalAlignment = HorizontalAlignment.Stretch;
        foreach (KeyValuePair<string, string> option in options)
        {
            ComboBoxItem item = new ComboBoxItem { Content = option.Value, Tag = option.Key };
            box.Items.Add(item);
            if (option.Key == current)
            {
                box.SelectedItem = item;
            }
        }

        box.SelectionChanged += delegate
        {
            if ((box.SelectedItem as ComboBoxItem)?.Tag is string picked)
            {
                changed(picked);
            }
        };
        into.Children.Add(box);
        return box;
    }

    public static Grid Pair(Panel into)
    {
        Grid grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        into.Children.Add(grid);
        return grid;
    }

    public static StackPanel Side(Grid pair, bool right)
    {
        StackPanel side = new StackPanel();
        Grid.SetColumn(side, right ? 2 : 0);
        pair.Children.Add(side);
        return side;
    }

    public static void BrightenOnHover(Border tile)
    {
        Brush normal = tile.Background;
        tile.MouseEnter += delegate
        {
            tile.Background = Brush("HoverBrush");
        };
        tile.MouseLeave += delegate
        {
            tile.Background = normal;
        };
    }

    public static void Warn(string text)
    {
        MessageBox.Show(text, "Expansion Store Studio", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static bool Ask(string text)
    {
        return MessageBox.Show(text, "Expansion Store Studio", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}
