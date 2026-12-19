using System.IO;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PoseWindow
{
    private readonly Expander _lighting = new Expander();
    private readonly ComboBox _preset = new ComboBox();
    private readonly ComboBox _colour = new ComboBox();
    private readonly Slider _brightness = new Slider();
    private readonly Slider _fill = new Slider();
    private readonly Slider _rim = new Slider();
    private readonly Slider _horizontal = new Slider();
    private readonly Slider _vertical = new Slider();
    private bool _syncLights;
    private bool _lightsChanged;

    private void AddLighting(Panel root)
    {
        _lighting.Header = "LIGHTING";
        _lighting.Foreground = Ui.Brush("TextBrush");
        _lighting.Margin = new Thickness(0, 10, 0, 0);
        root.Children.Add(_lighting);
        StackPanel body = new StackPanel();
        _lighting.Content = body;
        WrapPanel row = Ui.Buttons(body);
        AddChoice(row, "Preset", _preset, new string[] { "Original", "Soft", "Studio", "Bright", "Dramatic", "Custom" });
        AddChoice(row, "Light colour", _colour, new string[] { "Neutral", "Warm", "Cool" });
        Ui.Button(
            row,
            "Reset lighting",
            delegate
            {
                ApplyLighting(new CardLighting());
            }
        );
        WrapPanel controls = new WrapPanel();
        body.Children.Add(controls);
        AddSlider(controls, "Brightness", _brightness, 0, 250, "%");
        AddSlider(controls, "Fill light", _fill, 0, 150, "%");
        AddSlider(controls, "Rim light", _rim, 0, 150, "%");
        AddSlider(controls, "Horizontal", _horizontal, -90, 90, "\u00b0");
        AddSlider(controls, "Vertical", _vertical, -60, 90, "\u00b0");
        ShowLighting(CardLighting.Current);
        _preset.SelectionChanged += delegate
        {
            if (!_syncLights && _preset.SelectedItem is string name)
            {
                if (name == "Custom")
                {
                    AdjustLighting();
                }
                else
                {
                    ApplyLighting(CardLighting.ForPreset(name));
                }
            }
        };
        _colour.SelectionChanged += delegate
        {
            AdjustLighting();
        };
        _lighting.Expanded += ResizePreview;
        _lighting.Collapsed += ResizePreview;
    }

    private void ResizePreview(object sender, RoutedEventArgs args)
    {
        FitStage();
        SetView(_view);
    }

    private static void AddChoice(Panel row, string label, ComboBox box, string[] choices)
    {
        row.Children.Add(
            new TextBlock
            {
                Text = label,
                Width = 82,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            }
        );
        box.ItemsSource = choices;
        box.Width = 135;
        box.Margin = new Thickness(0, 0, 18, 6);
        row.Children.Add(box);
    }

    private void AddSlider(Panel controls, string name, Slider slider, int minimum, int maximum, string unit)
    {
        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Horizontal;
        row.Margin = new Thickness(0, 8, 0, 4);
        controls.Children.Add(row);
        row.Children.Add(new TextBlock { Text = name, Width = 85 });
        slider.Width = 135;
        slider.Minimum = minimum;
        slider.Maximum = maximum;
        slider.IsSnapToTickEnabled = true;
        slider.TickFrequency = 1;
        slider.ToolTip = name;
        row.Children.Add(slider);
        TextBlock value = new TextBlock
        {
            Text = "0" + unit,
            Width = 55,
            Margin = new Thickness(8, 0, 0, 0),
        };
        row.Children.Add(value);
        slider.ValueChanged += delegate
        {
            value.Text = Math.Round(slider.Value) + unit;
            AdjustLighting();
        };
    }

    private void ShowLighting(CardLighting settings)
    {
        _syncLights = true;
        _preset.SelectedItem = settings.Preset;
        _colour.SelectedItem = settings.Colour;
        _brightness.Value = settings.Brightness;
        _fill.Value = settings.Fill;
        _rim.Value = settings.Rim;
        _horizontal.Value = settings.Horizontal;
        _vertical.Value = settings.Vertical;
        _syncLights = false;
    }

    private void AdjustLighting()
    {
        if (_syncLights)
        {
            return;
        }
        ApplyLighting(
            new CardLighting(
                "Custom",
                (int)_brightness.Value,
                (int)_fill.Value,
                (int)_rim.Value,
                (int)_horizontal.Value,
                (int)_vertical.Value,
                (string)_colour.SelectedItem
            )
        );
    }

    private void ApplyLighting(CardLighting settings)
    {
        CardLighting.Current = settings;
        _lightsChanged = true;
        ShowLighting(settings);
        SetView(_view.Copy());
    }

    private void SaveLighting()
    {
        if (!_lightsChanged)
        {
            return;
        }
        try
        {
            CardLighting.Current.Save();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Could not save lighting settings. " + error.Message, "Studio");
        }
    }
}
