using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private const string DefaultWindowBackground = "#111017";
    private const string DefaultPanelBackground = "#1B1924";
    private const string DefaultTextColor = "#F3EFFA";
    private readonly Dictionary<string, SolidColorBrush> _themeColors = new Dictionary<string, SolidColorBrush>();

    private static Color ThemeColor(string value, string fallback)
    {
        return TryColor(value, out Color color) ? color : ParseColor(fallback);
    }

    private void ApplyTheme()
    {
        Color page = ThemeColor(_settings.WindowBackground, DefaultWindowBackground);
        Color panel = ThemeColor(_settings.PanelBackground, DefaultPanelBackground);
        Color text = ThemeColor(_settings.TextColor, DefaultTextColor);
        Color accent = ThemeColor(_settings.Accent, Lavender);
        Color dim = ThemeShade(
            "#C3BBD2",
            page,
            text,
            0.78,
            string.IsNullOrEmpty(_settings.TextColor) && string.IsNullOrEmpty(_settings.WindowBackground)
        );
        bool defaultSurfaces = page == ParseColor(DefaultWindowBackground) && panel == ParseColor(DefaultPanelBackground);
        bool defaultAccent = accent == ParseColor(Lavender);
        Color field = ThemeShade("#292537", panel, text, 0.08, defaultSurfaces);
        Color button = ThemeShade("#342D44", panel, accent, 0.18, defaultSurfaces && defaultAccent);
        Color hover = ThemeShade("#433B55", panel, accent, 0.24, defaultSurfaces && defaultAccent);
        Color picked = ThemeShade("#403456", panel, accent, 0.30, defaultSurfaces && defaultAccent);
        Color buttonHover = ThemeShade("#564A70", panel, accent, 0.36, defaultSurfaces && defaultAccent);
        Color line = ThemeShade("#413954", panel, text, 0.16, defaultSurfaces);
        SetThemeColor(page, "PageBrush");
        SetThemeColor(panel, "PanelBrush");
        SetThemeColor(
            text,
            "TextBrush",
            "ButtonForegroundPointerOver",
            "TextFillColorPrimaryBrush",
            "ComboBoxForeground",
            "TextControlForeground"
        );
        SetThemeColor(dim, "DimBrush");
        SetThemeColor(
            accent,
            "GoldBrush",
            "SilverBrush",
            "AccentTextBrush",
            "ButtonBorderBrushPointerOver",
            "ComboBoxBorderBrushPointerOver",
            "TextControlBorderBrushPointerOver",
            "CheckBoxBorderBrushUncheckedPointerOver",
            "CheckBoxBorderBrushCheckedPointerOver"
        );
        SetThemeColor(AccentForeground(accent), "AccentForegroundBrush");
        SetThemeColor(field, "FieldBrush", "ComboBoxBackground", "TextControlBackground");
        SetThemeColor(button, "ButtonBackground");
        SetThemeColor(
            hover,
            "HoverBrush",
            "ComboBoxBackgroundPointerOver",
            "CheckBoxBackgroundUncheckedPointerOver",
            "ListBoxItemUnselectedBackgroundPointerOverThemeBrush",
            "ListViewItemBackgroundPointerOver",
            "TreeViewItemBackgroundPointerOver",
            "MenuBarItemBackgroundPointerOver"
        );
        SetThemeColor(buttonHover, "ButtonBackgroundPointerOver");
        SetThemeColor(picked, "PickedBrush");
        SetThemeColor(line, "LineBrush");
        SetThemeColor(ThemeShade("#3B324E", panel, accent, 0.14, defaultSurfaces && defaultAccent), "TextControlBackgroundPointerOver");
        SetThemeColor(ThemeShade("#0D0C12", page, Colors.Black, 0.23, defaultSurfaces), "RailBrush");
        SetThemeColor(ThemeShade("#17141F", page, panel, 0.48, defaultSurfaces), "ToolbarBrush");
    }

    private void SetThemeColor(Color color, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (!_themeColors.TryGetValue(key, out SolidColorBrush? source))
            {
                source = new SolidColorBrush(color);
                SolidColorBrush brush = new SolidColorBrush(color);
                BindingOperations.SetBinding(
                    brush,
                    SolidColorBrush.ColorProperty,
                    new Binding(nameof(SolidColorBrush.Color)) { Source = source }
                );
                Application.Current.Resources[key] = brush;
                _themeColors.Add(key, source);
            }
            else
            {
                source.Color = color;
            }
        }
    }

    private static Color ThemeShade(string fallback, Color from, Color to, double amount, bool useDefault)
    {
        return useDefault
            ? ParseColor(fallback)
            : Color.FromRgb(
                (byte)Math.Round(from.R * (1 - amount) + to.R * amount),
                (byte)Math.Round(from.G * (1 - amount) + to.G * amount),
                (byte)Math.Round(from.B * (1 - amount) + to.B * amount)
            );
    }

    private static Color AccentForeground(Color color)
    {
        double luminance = 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        return luminance >= 0.179 ? Colors.Black : Colors.White;
    }

    private static double Linear(byte channel)
    {
        double value = channel / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private void AddThemePicker(StackPanel panel)
    {
        (string Label, string Default, Func<string> Read, Action<string> Write)[] roles =
        {
            ("Accent", Lavender, () => _settings.Accent, value => _settings.Accent = value),
            ("Window background", DefaultWindowBackground, () => _settings.WindowBackground, value => _settings.WindowBackground = value),
            ("Panel background", DefaultPanelBackground, () => _settings.PanelBackground, value => _settings.PanelBackground = value),
            ("Text color", DefaultTextColor, () => _settings.TextColor, value => _settings.TextColor = value),
        };
        ComboBox role = new ComboBox
        {
            Width = 220,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 10, 0, 8),
        };
        System.Windows.Automation.AutomationProperties.SetName(role, "Theme color");
        foreach ((string label, _, _, _) in roles)
        {
            role.Items.Add(label);
        }
        role.SelectedIndex = 0;
        panel.Children.Add(role);
        AccentPicker picker = new AccentPicker(ThemeColor(_settings.Accent, Lavender));
        bool loading = false;
        picker.Changed += color =>
        {
            if (!loading)
            {
                roles[role.SelectedIndex].Write(Hex(color));
                ApplyTheme();
            }
        };
        picker.Committed += () =>
        {
            if (!loading)
            {
                _settings.Save();
            }
        };
        role.SelectionChanged += (_, _) =>
        {
            loading = true;
            picker.Select(ThemeColor(roles[role.SelectedIndex].Read(), roles[role.SelectedIndex].Default));
            loading = false;
        };
        panel.Children.Add(picker);
        Button reset = new Button
        {
            Content = "Reset theme",
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0),
        };
        reset.Click += (_, _) =>
        {
            foreach ((_, _, _, Action<string> write) in roles)
            {
                write("");
            }
            loading = true;
            picker.Select(ParseColor(roles[role.SelectedIndex].Default));
            loading = false;
            ApplyTheme();
            _settings.Save();
        };
        panel.Children.Add(reset);
    }
}
