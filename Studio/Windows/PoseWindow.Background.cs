using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PoseWindow
{
    private const double TileSize = 12;

    private static readonly PictureDesign _background = new PictureDesign { Background = PictureDesign.NoBackground };

    private readonly ComboBox _backgrounds = new ComboBox();
    private Button? _change;

    private void AddBackgrounds(Panel into)
    {
        StackPanel row = new StackPanel();
        row.Orientation = Orientation.Vertical;
        row.Margin = new Thickness(0, 10, 0, 0);
        into.Children.Add(row);

        TextBlock label = new TextBlock();
        label.Text = "Background";
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.Foreground = Ui.Brush("DimBrush");
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Margin = new Thickness(0, 0, 8, 0);
        row.Children.Add(label);

        _backgrounds.HorizontalAlignment = HorizontalAlignment.Stretch;
        _backgrounds.Items.Add(new ComboBoxItem { Content = "Transparent", Tag = PictureDesign.NoBackground });
        _backgrounds.Items.Add(new ComboBoxItem { Content = "Store background", Tag = PictureDesign.StoreBackground });
        _backgrounds.Items.Add(new ComboBoxItem { Content = "My own picture", Tag = PictureDesign.PictureBackground });
        row.Children.Add(_backgrounds);
        _change = Ui.Button(row, "Change picture", AskForBackground);
        _change.Margin = new Thickness(0, 6, 0, 0);
        SelectBackground();
        _backgrounds.SelectionChanged += delegate
        {
            string picked = (_backgrounds.SelectedItem as ComboBoxItem)?.Tag as string ?? PictureDesign.NoBackground;
            if (picked == _background.Background)
            {
                return;
            }
            if (picked == PictureDesign.PictureBackground && _background.BackgroundPicture == null)
            {
                AskForBackground();
                return;
            }
            UseBackground(picked, _background.BackgroundPicture);
        };
    }

    private void AskForBackground()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            try
            {
                UseBackground(PictureDesign.PictureBackground, PictureLayer.FromFile(file, "Background"));
                return;
            }
            catch (Exception)
            {
                Ui.Warn("That picture can't be opened.");
            }
        }

        Dispatcher.BeginInvoke(SelectBackground);
    }

    public void UseBackground(string background, PictureLayer? picture)
    {
        _background.Background = background;
        _background.BackgroundPicture = picture;
        SelectBackground();
        ShowBackground();
    }

    private void SelectBackground()
    {
        foreach (ComboBoxItem item in _backgrounds.Items)
        {
            if (item.Tag as string == _background.Background)
            {
                _backgrounds.SelectedItem = item;
            }
        }
        if (_change != null)
        {
            _change.Visibility = _background.Background == PictureDesign.PictureBackground ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void ShowBackground()
    {
        if (_background.Background == PictureDesign.PictureBackground && _background.BackgroundPicture?.Picture != null)
        {
            ImageBrush brush = new ImageBrush(_background.BackgroundPicture.Picture);
            brush.Stretch = Stretch.UniformToFill;
            _stage.Background = brush;
            return;
        }

        _stage.Background = _background.Background == PictureDesign.StoreBackground ? ImageTool.Backdrop() : Checkers();
    }

    private static Brush Checkers()
    {
        GeometryGroup squares = new GeometryGroup();
        squares.Children.Add(new RectangleGeometry(new Rect(0, 0, 1, 1)));
        squares.Children.Add(new RectangleGeometry(new Rect(1, 1, 1, 1)));
        DrawingGroup drawing = new DrawingGroup();
        drawing.Children.Add(
            new GeometryDrawing(new SolidColorBrush(Color.FromRgb(44, 46, 44)), null, new RectangleGeometry(new Rect(0, 0, 2, 2)))
        );
        drawing.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(58, 60, 58)), null, squares));
        DrawingBrush brush = new DrawingBrush(drawing);
        brush.TileMode = TileMode.Tile;
        brush.ViewportUnits = BrushMappingMode.Absolute;
        brush.Viewport = new Rect(0, 0, TileSize * 2, TileSize * 2);
        brush.Freeze();
        return brush;
    }

    private static byte[]? DrawBackground(int width, int height)
    {
        if (_background.Background == PictureDesign.NoBackground)
        {
            return null;
        }

        DrawingVisual visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = visual.RenderOpen())
        {
            _background.Draw(drawing, width, height, true);
        }
        RenderTargetBitmap rendered = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rendered.Render(visual);
        byte[] pixels = new byte[width * height * 4];
        rendered.CopyPixels(pixels, width * 4, 0);
        return pixels;
    }

    private static void PutBehind(byte[] pixels, byte[] behind)
    {
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int alpha = pixels[i + 3];
            for (int part = 0; part < 3; part++)
            {
                pixels[i + part] = (byte)((pixels[i + part] * alpha + behind[i + part] * (255 - alpha)) / 255);
            }
            pixels[i + 3] = (byte)(alpha + behind[i + 3] * (255 - alpha) / 255);
        }
    }

    private static string? PutBackgroundIn(string file)
    {
        if (_background.Background == PictureDesign.NoBackground)
        {
            return null;
        }

        try
        {
            BitmapSource? item = ImageTool.TryRead(file, 0);
            if (item == null)
            {
                return "Couldn't add the background: the picture can't be read.";
            }

            FormatConvertedBitmap converted = new FormatConvertedBitmap(item, PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            byte[] pixels = new byte[width * height * 4];
            converted.CopyPixels(pixels, width * 4, 0);
            PutBehind(pixels, DrawBackground(width, height)!);

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(
                BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4))
            );
            using FileStream stream = File.Create(file);
            encoder.Save(stream);
            return null;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return "Couldn't add the background: " + error.Message;
        }
    }
}
