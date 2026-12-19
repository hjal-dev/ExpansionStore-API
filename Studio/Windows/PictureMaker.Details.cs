using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PictureMaker
{
    private static readonly string[] Swatches = new string[]
    {
        "#E5E2CB",
        "#FFFFFF",
        "#000000",
        "#1C211F",
        "#D9A441",
        "#B03A2E",
        "#4F7A45",
        "#3C6E91",
    };

    private void ShowSelected()
    {
        _view.Selected = Selected;
        _view.InvalidateVisual();
        _details.Children.Clear();
        _sizeSlider = null;
        _turnSlider = null;
        _textBox = null;
        PictureLayer? layer = Selected;
        if (layer != null)
        {
            if (layer.Text != null)
            {
                ShowTextDetails(layer.Text);
            }
            ShowLayerDetails(layer);
        }
        ShowBackground();
    }

    private void ShowTextDetails(TextStyle text)
    {
        _textBox = Ui.TextField(
            _details,
            "Text",
            text.Text,
            delegate(string value)
            {
                Remember("text");
                text.Text = value;
                RenameSelected();
                _view.InvalidateVisual();
            },
            true
        );
        List<KeyValuePair<string, string>> fonts = new List<KeyValuePair<string, string>>();
        fonts.Add(new KeyValuePair<string, string>(TextStyle.Store, StoreFont.IsLoaded ? "Bender" : "Narrow (Bender unavailable)"));
        fonts.Add(new KeyValuePair<string, string>(TextStyle.Narrow, "Narrow"));
        fonts.Add(new KeyValuePair<string, string>(TextStyle.Plain, "Plain"));
        Ui.Choice(
            _details,
            "Font",
            fonts,
            text.Font,
            delegate(string value)
            {
                Remember("");
                text.Font = value;
                _view.InvalidateVisual();
            }
        );
        AddColor(
            _details,
            "Colour",
            text.Color,
            delegate(string value)
            {
                Remember("textColor");
                text.Color = value;
                _view.InvalidateVisual();
            }
        );
        Ui.Toggle(
            _details,
            "Bold",
            text.Bold,
            delegate(bool value)
            {
                Remember("");
                text.Bold = value;
                _view.InvalidateVisual();
            }
        );
        Ui.Toggle(
            _details,
            "Shadow",
            text.Shadow,
            delegate(bool value)
            {
                Remember("");
                text.Shadow = value;
                _view.InvalidateVisual();
            },
            "Makes the text easier to read on a picture"
        );
    }

    private void ShowLayerDetails(PictureLayer layer)
    {
        _sizeSlider = AddSlider(
            "Size",
            Math.Log2(SmallestZoom),
            Math.Log2(BiggestZoom),
            Math.Log2(layer.Adjust.Zoom),
            delegate(double value)
            {
                return Math.Round(Math.Pow(2, value) * 100) + "%";
            },
            delegate(double value)
            {
                Remember("size");
                layer.Adjust = MakeAdjust(Math.Pow(2, value), layer.Adjust.X, layer.Adjust.Y);
                _view.InvalidateVisual();
            }
        );
        _turnSlider = AddSlider(
            "Turn",
            -180,
            180,
            layer.Rotation,
            delegate(double value)
            {
                return Math.Round(Snap(value)) + "°";
            },
            delegate(double value)
            {
                Remember("turn");
                layer.Rotation = Snap(value);
                _view.InvalidateVisual();
            }
        );
        AddSlider(
            "See-through",
            0,
            100,
            (1 - layer.Opacity) * 100,
            delegate(double value)
            {
                return Math.Round(value) + "%";
            },
            delegate(double value)
            {
                Remember("opacity");
                layer.Opacity = 1 - value / 100;
                _view.InvalidateVisual();
            }
        );

        WrapPanel buttons = Ui.Buttons(_details);
        Ui.Button(buttons, "Centre", CentreLayer, "Moves it to the middle");
        if (layer.Picture != null)
        {
            Ui.Button(buttons, "Mirror", FlipLayer, "Swaps left and right");
        }
        Ui.Button(buttons, "Reset", ResetLayer, "Back to the middle, normal size, not turned");
    }

    private void ShowBackground()
    {
        Ui.Heading(_details, "Background");
        List<KeyValuePair<string, string>> options = new List<KeyValuePair<string, string>>();
        options.Add(new KeyValuePair<string, string>(PictureDesign.StoreBackground, "Store card background"));
        options.Add(new KeyValuePair<string, string>(PictureDesign.ColorBackground, "One colour"));
        options.Add(new KeyValuePair<string, string>(PictureDesign.PictureBackground, "Your own picture"));
        options.Add(new KeyValuePair<string, string>(PictureDesign.NoBackground, "See-through"));
        Ui.Choice(_details, "Behind everything", options, _design.Background, PickBackground);
        if (_design.Background == PictureDesign.ColorBackground)
        {
            AddColor(
                _details,
                "Colour",
                _design.BackgroundColor,
                delegate(string value)
                {
                    Remember("background");
                    _design.BackgroundColor = value;
                    _view.InvalidateVisual();
                }
            );
        }
        else if (_design.Background == PictureDesign.PictureBackground)
        {
            WrapPanel buttons = Ui.Buttons(_details);
            Ui.Button(buttons, "Change picture", ChangeBackgroundPicture);
        }
        else if (_design.Background == PictureDesign.NoBackground)
        {
            TextBlock note = new TextBlock();
            note.Text = "Only for 'Save as file'.";
            note.TextWrapping = TextWrapping.Wrap;
            note.Foreground = Ui.Brush("DimBrush");
            note.Margin = new Thickness(0, 6, 0, 0);
            _details.Children.Add(note);
        }
    }

    private Slider AddSlider(string label, double least, double most, double value, Func<double, string> describe, Action<double> changed)
    {
        DockPanel row = new DockPanel();
        row.Margin = new Thickness(0, 10, 0, 0);
        TextBlock number = new TextBlock();
        number.Text = describe(value);
        number.Foreground = Ui.Brush("TextBrush");
        DockPanel.SetDock(number, Dock.Right);
        row.Children.Add(number);
        TextBlock name = new TextBlock();
        name.Text = label;
        name.Foreground = Ui.Brush("DimBrush");
        row.Children.Add(name);
        _details.Children.Add(row);

        Slider slider = new Slider();
        slider.Minimum = least;
        slider.Maximum = most;
        slider.Value = value;
        slider.ValueChanged += delegate
        {
            number.Text = describe(slider.Value);
            if (!_filling)
            {
                changed(slider.Value);
            }
        };
        _details.Children.Add(slider);
        return slider;
    }

    private static void AddColor(Panel into, string label, string value, Action<string> changed)
    {
        TextBox? box = null;
        box = Ui.TextField(
            into,
            label,
            value,
            delegate(string text)
            {
                bool valid = PictureDesign.TryReadColor(text, out Color _);
                box!.BorderBrush = valid ? Ui.Brush("LineBrush") : Ui.Brush("ErrorBrush");
                if (valid)
                {
                    changed(text);
                }
            }
        );
        box.ToolTip = "A colour code like #D9A441";
        WrapPanel row = new WrapPanel();
        row.Margin = new Thickness(0, 6, 0, 0);
        foreach (string swatch in Swatches)
        {
            Border tile = new Border();
            tile.Width = 24;
            tile.Height = 24;
            tile.Margin = new Thickness(0, 0, 6, 0);
            tile.Background = new SolidColorBrush(PictureDesign.ReadColor(swatch, Colors.Black));
            tile.BorderBrush = Ui.Brush("LineBrush");
            tile.BorderThickness = new Thickness(1);
            tile.Cursor = Cursors.Hand;
            tile.ToolTip = swatch;
            tile.MouseLeftButtonDown += delegate
            {
                box.Text = swatch;
            };
            row.Children.Add(tile);
        }
        into.Children.Add(row);
    }

    private static double Snap(double turn)
    {
        double nearest = Math.Round(turn / 90) * 90;
        return Math.Abs(turn - nearest) < 3 ? nearest : turn;
    }

    private static PictureAdjust MakeAdjust(double zoom, double x, double y)
    {
        return new PictureAdjust
        {
            Zoom = Math.Clamp(zoom, SmallestZoom, BiggestZoom),
            X = Math.Clamp(x, -2, 2),
            Y = Math.Clamp(y, -2, 2),
        };
    }

    private void ShowSliders(PictureLayer layer)
    {
        _filling = true;
        if (_sizeSlider != null)
        {
            _sizeSlider.Value = Math.Log2(layer.Adjust.Zoom);
        }
        if (_turnSlider != null)
        {
            _turnSlider.Value = layer.Rotation;
        }
        _filling = false;
    }
}
