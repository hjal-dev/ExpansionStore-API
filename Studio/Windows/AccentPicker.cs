using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ExpansionStore.App.Windows;

internal sealed class AccentPicker : StackPanel
{
    private readonly Grid _field = new Grid
    {
        Height = 142,
        Focusable = true,
        Cursor = Cursors.Cross,
    };
    private readonly Canvas _markers = new Canvas { IsHitTestVisible = false };
    private readonly Ellipse _marker = new Ellipse
    {
        Width = 12,
        Height = 12,
        StrokeThickness = 2,
    };
    private readonly Slider _hue = new Slider
    {
        Maximum = 360,
        IsMoveToPointEnabled = true,
        ToolTip = "Hue",
    };
    private readonly TextBox _hex = new TextBox
    {
        Width = 105,
        MaxLength = 7,
        ToolTip = "Hex color",
        Name = "AccentHex",
    };
    private readonly Border _swatch = new Border
    {
        Width = 32,
        Margin = new Thickness(8, 0, 0, 0),
        BorderThickness = new Thickness(1),
    };
    private double _saturation;
    private double _brightness;
    private bool _syncing;
    private Color _color;

    public event Action<Color>? Changed;
    public event Action? Committed;

    public AccentPicker(Color current)
    {
        Width = 310;
        HorizontalAlignment = HorizontalAlignment.Left;
        AutomationProperties.SetName(_field, "Saturation and brightness");
        AutomationProperties.SetHelpText(_field, "Left and right adjust saturation. Up and down adjust brightness.");
        AutomationProperties.SetName(_hue, "Hue");
        AutomationProperties.SetName(_hex, "Accent hex color");
        _field.Children.Add(new Border { Background = Gradient(Colors.White, Colors.Transparent, false) });
        _field.Children.Add(new Border { Background = Gradient(Color.FromArgb(0, 0, 0, 0), Colors.Black, true) });
        _markers.Children.Add(_marker);
        _field.Children.Add(_markers);
        Children.Add(_field);

        LinearGradientBrush rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        for (int step = 0; step <= 6; step++)
        {
            rainbow.GradientStops.Add(new GradientStop(FromHsv(step * 60, 1, 1), step / 6d));
        }
        Children.Add(
            new Border
            {
                Background = rainbow,
                Child = _hue,
                Margin = new Thickness(0, 8, 0, 8),
            }
        );
        StackPanel hexRow = new StackPanel { Orientation = Orientation.Horizontal };
        hexRow.Children.Add(_hex);
        _swatch.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        hexRow.Children.Add(_swatch);
        Children.Add(hexRow);

        _field.SizeChanged += (_, _) => PlaceMarker();
        _field.MouseLeftButtonDown += (_, args) =>
        {
            _field.Focus();
            _field.CaptureMouse();
            PointAt(args.GetPosition(_field));
        };
        _field.MouseMove += (_, args) =>
        {
            if (_field.IsMouseCaptured && args.LeftButton == MouseButtonState.Pressed)
            {
                PointAt(args.GetPosition(_field));
            }
        };
        _field.MouseLeftButtonUp += (_, _) => _field.ReleaseMouseCapture();
        _field.LostMouseCapture += (_, _) => Committed?.Invoke();
        _field.PreviewKeyDown += (_, args) =>
        {
            switch (args.Key)
            {
                case Key.Left:
                    _saturation -= 0.02;
                    break;
                case Key.Right:
                    _saturation += 0.02;
                    break;
                case Key.Up:
                    _brightness += 0.02;
                    break;
                case Key.Down:
                    _brightness -= 0.02;
                    break;
                default:
                    return;
            }
            _saturation = Math.Clamp(_saturation, 0, 1);
            _brightness = Math.Clamp(_brightness, 0, 1);
            UpdateColor();
            Committed?.Invoke();
            args.Handled = true;
        };
        _hue.ValueChanged += (_, _) =>
        {
            if (!_syncing)
            {
                UpdateColor();
            }
        };
        _hue.PreviewMouseLeftButtonUp += (_, _) => Committed?.Invoke();
        _hue.PreviewKeyUp += (_, _) => Committed?.Invoke();
        _hue.LostMouseCapture += (_, _) => Committed?.Invoke();
        _hex.LostKeyboardFocus += (_, _) => CommitHex();
        _hex.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter)
            {
                CommitHex();
                args.Handled = true;
            }
        };
        Select(current);
    }

    public void Select(Color color)
    {
        double red = color.R / 255d;
        double green = color.G / 255d;
        double blue = color.B / 255d;
        _brightness = Math.Max(red, Math.Max(green, blue));
        double range = _brightness - Math.Min(red, Math.Min(green, blue));
        _saturation = _brightness == 0 ? 0 : range / _brightness;
        if (range > 0)
        {
            double segment =
                _brightness == red ? (green - blue) / range
                : _brightness == green ? 2 + (blue - red) / range
                : 4 + (red - green) / range;
            _syncing = true;
            _hue.Value = (segment * 60 + 360) % 360;
            _syncing = false;
        }
        ShowColor(color);
        Committed?.Invoke();
    }

    private void CommitHex()
    {
        if (MainWindow.TryColor(_hex.Text.Trim(), out Color color) && color != _color)
        {
            Select(color);
        }
        else
        {
            _hex.Text = MainWindow.Hex(_color);
        }
    }

    private void PointAt(Point position)
    {
        if (_field.ActualWidth <= 0 || _field.ActualHeight <= 0)
        {
            return;
        }
        _saturation = Math.Clamp(position.X / _field.ActualWidth, 0, 1);
        _brightness = 1 - Math.Clamp(position.Y / _field.ActualHeight, 0, 1);
        UpdateColor();
    }

    private void UpdateColor()
    {
        ShowColor(FromHsv(_hue.Value, _saturation, _brightness));
    }

    private void ShowColor(Color color)
    {
        _color = color;
        _field.Background = new SolidColorBrush(FromHsv(_hue.Value, 1, 1));
        _swatch.Background = new SolidColorBrush(color);
        _marker.Stroke = _brightness > 0.75 && _saturation < 0.6 ? Brushes.Black : Brushes.White;
        _hex.Text = MainWindow.Hex(color);
        PlaceMarker();
        Changed?.Invoke(color);
    }

    private void PlaceMarker()
    {
        Canvas.SetLeft(_marker, Math.Clamp(_field.ActualWidth * _saturation - 6, 0, Math.Max(0, _field.ActualWidth - 12)));
        Canvas.SetTop(_marker, Math.Clamp(_field.ActualHeight * (1 - _brightness) - 6, 0, Math.Max(0, _field.ActualHeight - 12)));
    }

    private static LinearGradientBrush Gradient(Color start, Color end, bool vertical)
    {
        return new LinearGradientBrush(start, end, new Point(0, 0), vertical ? new Point(0, 1) : new Point(1, 0));
    }

    private static Color FromHsv(double hue, double saturation, double brightness)
    {
        double chroma = brightness * saturation;
        double sector = hue % 360 / 60;
        double second = chroma * (1 - Math.Abs(sector % 2 - 1));
        (double red, double green, double blue) = (int)sector switch
        {
            0 => (chroma, second, 0d),
            1 => (second, chroma, 0d),
            2 => (0d, chroma, second),
            3 => (0d, second, chroma),
            4 => (second, 0d, chroma),
            _ => (chroma, 0d, second),
        };
        double offset = brightness - chroma;
        return Color.FromRgb(
            (byte)Math.Round((red + offset) * 255),
            (byte)Math.Round((green + offset) * 255),
            (byte)Math.Round((blue + offset) * 255)
        );
    }
}
