using System.Windows;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class LayerView : FrameworkElement
{
    private readonly double _width;
    private readonly double _height;
    private readonly double _scale;

    public LayerView(double width, double height, double scale)
    {
        _width = width;
        _height = height;
        _scale = scale;
        Width = width * scale;
        Height = height * scale;
        ClipToBounds = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public PictureDesign Design { get; set; } = new PictureDesign();

    public PictureLayer? Selected { get; set; }

    protected override void OnRender(DrawingContext drawing)
    {
        if (Design.Background != PictureDesign.StoreBackground)
        {
            DrawChecker(drawing);
        }
        drawing.PushTransform(new ScaleTransform(_scale, _scale));
        Design.Draw(drawing, _width, _height, true);
        drawing.Pop();
        if (Selected != null)
        {
            DrawFrame(drawing, Selected);
        }
    }

    private void DrawFrame(DrawingContext drawing, PictureLayer layer)
    {
        Rect place = layer.Place(_width, _height);
        place.Scale(_scale, _scale);
        Pen pen = new Pen(Ui.Brush("GoldBrush"), 1.5);
        pen.DashStyle = DashStyles.Dash;
        drawing.PushTransform(new RotateTransform(layer.Rotation, place.X + place.Width / 2, place.Y + place.Height / 2));
        drawing.DrawRectangle(null, pen, place);
        drawing.Pop();
    }

    private void DrawChecker(DrawingContext drawing)
    {
        drawing.DrawRectangle(new SolidColorBrush(Color.FromRgb(60, 60, 60)), null, new Rect(0, 0, Width, Height));
        Brush light = new SolidColorBrush(Color.FromRgb(85, 85, 85));
        double size = 16;
        for (double y = 0; y < Height; y += size)
        {
            for (double x = ((int)(y / size) % 2) * size; x < Width; x += size * 2)
            {
                drawing.DrawRectangle(light, null, new Rect(x, y, size, size));
            }
        }
    }
}
