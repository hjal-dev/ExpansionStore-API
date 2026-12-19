using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class PictureAdjuster : Window
{
    private const double MostWidth = 820;
    private const double MostHeight = 520;

    private readonly BitmapSource _picture;
    private readonly bool _crop;
    private readonly double _width;
    private readonly double _height;
    private readonly Canvas _canvas = new Canvas();
    private readonly Image _image = new Image();
    private readonly TextBlock _info = new TextBlock();
    private readonly StackPanel _purchaseText = new StackPanel();
    private Point _dragStart;
    private PictureAdjust _dragFrom = new PictureAdjust();
    private bool _dragging;

    public PictureAdjuster(string title, string source, int width, int height, bool crop, PictureAdjust start, bool textPanel)
    {
        Title = title;
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = 900;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;

        _picture = ImageTool.Read(source);
        _crop = crop;
        double scale = Math.Min(MostWidth / width, MostHeight / height);
        _width = width * scale;
        _height = height * scale;
        Adjust = new PictureAdjust
        {
            Zoom = start.Zoom,
            X = start.X,
            Y = start.Y,
        };

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(12);
        Content = root;

        TextBlock help = new TextBlock();
        help.Text = "Drag to move, scroll to zoom.";
        help.Foreground = Ui.Brush("DimBrush");
        help.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(help, Dock.Top);
        root.Children.Add(help);

        DockPanel bottom = new DockPanel();
        bottom.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(bottom, Dock.Bottom);
        Button use = new Button();
        use.Content = "Use this";
        use.IsDefault = true;
        use.Style = (Style)Application.Current.FindResource("GoldButton");
        use.Click += delegate
        {
            DialogResult = true;
        };
        DockPanel.SetDock(use, Dock.Right);
        Button cancel = new Button();
        cancel.Content = "Cancel";
        cancel.IsCancel = true;
        cancel.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(cancel, Dock.Right);
        Button reset = new Button();
        reset.Content = "Reset";
        reset.Margin = new Thickness(0, 0, 8, 0);
        reset.Click += delegate
        {
            Adjust = new PictureAdjust();
            Draw();
        };
        DockPanel.SetDock(reset, Dock.Right);
        bottom.Children.Add(use);
        bottom.Children.Add(cancel);
        bottom.Children.Add(reset);
        _info.Foreground = Ui.Brush("DimBrush");
        _info.VerticalAlignment = VerticalAlignment.Center;
        bottom.Children.Add(_info);
        root.Children.Add(bottom);

        _canvas.Width = _width;
        _canvas.Height = _height;
        _canvas.ClipToBounds = true;
        _canvas.Background = ImageTool.Backdrop();
        _canvas.Cursor = Cursors.SizeAll;
        _image.Source = _picture;
        _image.Stretch = Stretch.Fill;
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
        _canvas.Children.Add(_image);
        if (textPanel)
        {
            AddTextPanel();
        }
        _canvas.Children.Add(_purchaseText);

        _canvas.MouseLeftButtonDown += StartDrag;
        _canvas.MouseMove += MoveDrag;
        _canvas.MouseLeftButtonUp += EndDrag;
        _canvas.MouseWheel += ZoomWheel;

        Border frame = new Border();
        frame.BorderBrush = Ui.Brush("LineBrush");
        frame.BorderThickness = new Thickness(1);
        frame.HorizontalAlignment = HorizontalAlignment.Center;
        frame.VerticalAlignment = VerticalAlignment.Center;
        frame.Child = _canvas;
        root.Children.Add(frame);
        Draw();
    }

    public PictureAdjust Adjust { get; private set; }

    public void ShowAsPurchase(string name, string subtitle)
    {
        _image.Source = ImageTool.Grey(_picture);
        double scale = _width / CardShape.WideWidth;
        _purchaseText.IsHitTestVisible = false;
        _purchaseText.Width = _width * 0.85;
        _purchaseText.Margin = new Thickness(20 * scale, 0, 0, 0);
        Canvas.SetBottom(_purchaseText, 20 * scale);

        TextBlock title = new TextBlock();
        title.Text = name.ToUpperInvariant();
        title.FontFamily = StoreFont.Family;
        title.FontWeight = FontWeights.Bold;
        title.FontSize = 24 * scale;
        title.Foreground = new SolidColorBrush(Color.FromRgb(231, 229, 212));
        title.TextWrapping = TextWrapping.Wrap;
        _purchaseText.Children.Add(title);

        TextBlock line = new TextBlock();
        line.Text = subtitle;
        line.FontFamily = StoreFont.Family;
        line.FontSize = 16 * scale;
        line.Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 155));
        line.Margin = new Thickness(0, 5 * scale, 0, 0);
        line.TextWrapping = TextWrapping.Wrap;
        _purchaseText.Children.Add(line);
    }

    private void AddTextPanel()
    {
        Rectangle shade = new Rectangle();
        shade.Width = _width * 0.45;
        shade.Height = _height;
        shade.Fill = new SolidColorBrush(Color.FromArgb(110, 26, 26, 26));
        shade.Stroke = Ui.Brush("GoldBrush");
        shade.StrokeDashArray = new DoubleCollection { 4, 4 };
        shade.IsHitTestVisible = false;
        Canvas.SetLeft(shade, _width * 0.55);
        _canvas.Children.Add(shade);

        TextBlock label = new TextBlock();
        label.Text = "Name, price and Buy button";
        label.Foreground = Ui.Brush("GoldBrush");
        label.IsHitTestVisible = false;
        Canvas.SetLeft(label, _width * 0.55 + 10);
        Canvas.SetTop(label, 10);
        _canvas.Children.Add(label);
    }

    private void Draw()
    {
        Rect place = ImageTool.Place(_picture.PixelWidth, _picture.PixelHeight, _width, _height, _crop, Adjust);
        _image.Width = place.Width;
        _image.Height = place.Height;
        Canvas.SetLeft(_image, place.X);
        Canvas.SetTop(_image, place.Y);
        _info.Text = "Zoom " + Math.Round(Adjust.Zoom * 100) + " %";
    }

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(_canvas);
        _dragFrom = new PictureAdjust
        {
            Zoom = Adjust.Zoom,
            X = Adjust.X,
            Y = Adjust.Y,
        };
        _dragging = true;
        _canvas.CaptureMouse();
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        Point now = e.GetPosition(_canvas);
        Adjust = new PictureAdjust
        {
            Zoom = _dragFrom.Zoom,
            X = Math.Clamp(_dragFrom.X + (now.X - _dragStart.X) / _width, -2, 2),
            Y = Math.Clamp(_dragFrom.Y + (now.Y - _dragStart.Y) / _height, -2, 2),
        };
        Draw();
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        _canvas.ReleaseMouseCapture();
    }

    private void ZoomWheel(object sender, MouseWheelEventArgs e)
    {
        Point mouse = e.GetPosition(_canvas);
        Rect before = ImageTool.Place(_picture.PixelWidth, _picture.PixelHeight, _width, _height, _crop, Adjust);
        double zoom = Math.Clamp(Adjust.Zoom * Math.Pow(1.1, e.Delta / 120.0), 0.2, 8);
        double pointX = (mouse.X - before.X) / before.Width;
        double pointY = (mouse.Y - before.Y) / before.Height;
        PictureAdjust zoomed = new PictureAdjust { Zoom = zoom };
        Rect plain = ImageTool.Place(_picture.PixelWidth, _picture.PixelHeight, _width, _height, _crop, zoomed);
        double left = mouse.X - pointX * plain.Width;
        double top = mouse.Y - pointY * plain.Height;
        Adjust = new PictureAdjust
        {
            Zoom = zoom,
            X = Math.Clamp((left - plain.X) / _width, -2, 2),
            Y = Math.Clamp((top - plain.Y) / _height, -2, 2),
        };
        Draw();
        e.Handled = true;
    }
}
