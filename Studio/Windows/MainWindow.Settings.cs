using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private const string Lavender = "#C8B2FD";
    private FontFamily? _defaultInterfaceFont;

    private void ApplyAppearance()
    {
        if (_defaultInterfaceFont == null)
        {
            string file = Path.Combine(AppContext.BaseDirectory, "fonts", "gg sans Regular.ttf");
            if (File.Exists(file))
            {
                foreach (FontFamily family in Fonts.GetFontFamilies(new Uri(file)))
                {
                    _defaultInterfaceFont = family;
                    break;
                }
            }
        }

        Application.Current.Resources["DisplayFont"] = string.IsNullOrEmpty(_settings.InterfaceFont)
            ? _defaultInterfaceFont ?? Data.StoreFont.Family
            : new FontFamily(_settings.InterfaceFont);
        ApplyTheme();
    }

    private static Color ParseColor(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    internal static bool TryColor(string? hex, out Color color)
    {
        color = Colors.Transparent;
        if (
            hex == null
            || hex.Length != 7
            || hex[0] != '#'
            || !uint.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier, null, out uint rgb)
        )
        {
            return false;
        }
        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    internal static string Hex(Color color)
    {
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private void OnSettings(object sender, RoutedEventArgs args)
    {
        if (!MayLeaveAddons())
        {
            return;
        }

        if (SettingsHost.Content == null)
        {
            SettingsHost.Content = BuildSettings();
        }
        SwitchWorkspace(SettingsNav);
    }

    private ScrollViewer BuildSettings()
    {
        StackPanel page = new StackPanel
        {
            Margin = new Thickness(28),
            MaxWidth = 1120,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        page.Children.Add(
            new TextBlock
            {
                Text = "Settings",
                FontSize = 25,
                FontWeight = FontWeights.SemiBold,
            }
        );
        AddHeading(page, "Export folder");
        DockPanel folderRow = new DockPanel();
        TextBox folder = new TextBox
        {
            Text = _settings.ExportFolder,
            IsReadOnly = true,
            MinWidth = 160,
            ToolTip = "Default export folder",
        };
        Button browse = new Button { Content = "Browse", Margin = new Thickness(8, 0, 0, 0) };
        Button clear = new Button { Content = "Clear", Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(clear, Dock.Right);
        DockPanel.SetDock(browse, Dock.Right);
        folderRow.Children.Add(clear);
        folderRow.Children.Add(browse);
        folderRow.Children.Add(folder);
        browse.Click += delegate
        {
            OpenFolderDialog dialog = new OpenFolderDialog { Title = "Default export folder" };
            if (Directory.Exists(folder.Text))
            {
                dialog.InitialDirectory = folder.Text;
            }
            if (dialog.ShowDialog(this) == true)
            {
                folder.Text = dialog.FolderName;
            }
        };
        clear.Click += delegate
        {
            folder.Clear();
        };
        folder.TextChanged += delegate
        {
            _settings.ExportFolder = folder.Text;
            _settings.Save();
        };
        page.Children.Add(folderRow);

        Grid columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        columns.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        StackPanel appearance = new StackPanel();
        StackPanel shortcuts = new StackPanel();
        columns.Children.Add(appearance);
        columns.Children.Add(shortcuts);
        Grid.SetColumn(shortcuts, 2);
        page.Children.Add(columns);
        columns.SizeChanged += (_, args) =>
        {
            bool stacked = args.NewSize.Width < 720;
            Grid.SetColumnSpan(appearance, stacked ? 3 : 1);
            Grid.SetColumn(shortcuts, stacked ? 0 : 2);
            Grid.SetColumnSpan(shortcuts, stacked ? 3 : 1);
            Grid.SetRow(shortcuts, stacked ? 1 : 0);
        };

        AddHeading(appearance, "Appearance");
        ComboBox font = new ComboBox
        {
            MinWidth = 220,
            HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = "Studio font",
        };
        const string defaultFont = "GG Sans (default)";
        font.Items.Add(defaultFont);
        SortedSet<string> names = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (FontFamily family in Fonts.SystemFontFamilies)
        {
            names.Add(family.Source);
        }
        foreach (string name in names)
        {
            font.Items.Add(name);
        }
        font.SelectedItem = names.Contains(_settings.InterfaceFont) ? _settings.InterfaceFont : defaultFont;
        font.SelectionChanged += delegate
        {
            _settings.InterfaceFont = font.SelectedItem is string name && name != defaultFont ? name : "";
            ApplyAppearance();
            _settings.Save();
        };
        appearance.Children.Add(font);
        AddThemePicker(appearance);

        AddHeading(shortcuts, "Shortcuts");
        TextBlock message = new TextBlock { Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
        Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        foreach ((string name, KeyGesture _) in Commands)
        {
            DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            row.Children.Add(
                new TextBlock
                {
                    Text = name,
                    Width = 180,
                    VerticalAlignment = VerticalAlignment.Center,
                }
            );
            TextBox box = new TextBox
            {
                Text = GestureText(Shortcut(name)),
                IsReadOnly = true,
                Tag = "ShortcutCapture",
                ToolTip = "Focus and press a shortcut",
            };
            boxes[name] = box;
            box.PreviewKeyDown += (_, args) => CaptureShortcut(name, box, message, args);
            row.Children.Add(box);
            shortcuts.Children.Add(row);
        }
        Button reset = new Button
        {
            Content = "Reset shortcuts",
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0),
        };
        reset.Click += delegate
        {
            _settings.Shortcuts.Clear();
            _settings.Save();
            foreach ((string name, TextBox box) in boxes)
            {
                box.Text = GestureText(Shortcut(name));
            }
            message.Text = "";
            SwitchWorkspace(SettingsNav);
            ShowPage();
        };
        shortcuts.Children.Add(reset);
        shortcuts.Children.Add(message);
        ScrollViewer view = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        view.SetResourceReference(BackgroundProperty, "PageBrush");
        return view;
    }

    private static void AddHeading(StackPanel page, string text)
    {
        page.Children.Add(
            new TextBlock
            {
                Text = text,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 22, 0, 8),
            }
        );
    }
}
