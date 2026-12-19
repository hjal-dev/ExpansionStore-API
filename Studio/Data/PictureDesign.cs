using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExpansionStore.App.Data;

public class TextStyle
{
    public const string Store = "store";
    public const string Narrow = "narrow";
    public const string Plain = "plain";

    public string Text { get; set; } = "";
    public string Font { get; set; } = Store;
    public string Color { get; set; } = "#E5E2CB";
    public bool Bold { get; set; }
    public bool Shadow { get; set; } = true;

    public TextStyle Copy()
    {
        return (TextStyle)MemberwiseClone();
    }
}

public class PictureLayer
{
    private const double TextHeight = 0.14;

    private PictureLayer(string name)
    {
        Name = name;
    }

    public string Name { get; }
    public byte[]? Data { get; private set; }
    public BitmapSource? Picture { get; private set; }
    public TextStyle? Text { get; private set; }
    public PictureAdjust Adjust { get; set; } = new PictureAdjust();
    public double Rotation { get; set; }
    public double Opacity { get; set; } = 1;
    public bool Flip { get; set; }

    public string Label
    {
        get { return Text == null ? Name : "Text: " + Text.Text.ReplaceLineEndings(" "); }
    }

    public static PictureLayer FromFile(string file, string name)
    {
        return FromBytes(File.ReadAllBytes(file), name);
    }

    public static PictureLayer FromBytes(byte[] data, string name)
    {
        BitmapImage picture = new BitmapImage();
        picture.BeginInit();
        picture.CacheOption = BitmapCacheOption.OnLoad;
        picture.StreamSource = new MemoryStream(data);
        picture.EndInit();
        picture.Freeze();
        PictureLayer layer = new PictureLayer(name);
        layer.Data = data;
        layer.Picture = picture;
        return layer;
    }

    public static PictureLayer FromText(TextStyle text)
    {
        PictureLayer layer = new PictureLayer("Text");
        layer.Text = text;
        return layer;
    }

    public PictureLayer Copy()
    {
        PictureLayer copy = (PictureLayer)MemberwiseClone();
        copy.Text = Text?.Copy();
        return copy;
    }

    public Rect Place(double width, double height)
    {
        Size size = PlainSize(width, height);
        double drawnWidth = size.Width * Adjust.Zoom;
        double drawnHeight = size.Height * Adjust.Zoom;
        return new Rect(
            (width - drawnWidth) / 2 + Adjust.X * width,
            (height - drawnHeight) / 2 + Adjust.Y * height,
            drawnWidth,
            drawnHeight
        );
    }

    public bool Covers(Point point, double width, double height)
    {
        Rect place = Place(width, height);
        Matrix turn = new Matrix();
        turn.RotateAt(-Rotation, place.X + place.Width / 2, place.Y + place.Height / 2);
        Point straight = turn.Transform(point);
        if (!place.Contains(straight))
        {
            return false;
        }
        if (Picture == null)
        {
            return true;
        }

        double across = (straight.X - place.X) / place.Width;
        double down = (straight.Y - place.Y) / place.Height;
        int x = Math.Clamp((int)((Flip ? 1 - across : across) * Picture.PixelWidth), 0, Picture.PixelWidth - 1);
        int y = Math.Clamp((int)(down * Picture.PixelHeight), 0, Picture.PixelHeight - 1);
        FormatConvertedBitmap pixel = new FormatConvertedBitmap(
            new CroppedBitmap(Picture, new Int32Rect(x, y, 1, 1)),
            PixelFormats.Bgra32,
            null,
            0
        );
        byte[] color = new byte[4];
        pixel.CopyPixels(color, 4, 0);
        return color[3] > 20;
    }

    public void Draw(DrawingContext drawing, double width, double height)
    {
        Rect place = Place(width, height);
        drawing.PushTransform(new RotateTransform(Rotation, place.X + place.Width / 2, place.Y + place.Height / 2));
        drawing.PushOpacity(Opacity);
        if (Picture != null)
        {
            drawing.PushTransform(new ScaleTransform(Flip ? -1 : 1, 1, place.X + place.Width / 2, 0));
            drawing.DrawImage(Picture, place);
            drawing.Pop();
        }
        else if (Text != null)
        {
            DrawText(drawing, Text, place, Math.Min(width, height) * TextHeight);
        }
        drawing.Pop();
        drawing.Pop();
    }

    private void DrawText(DrawingContext drawing, TextStyle style, Rect place, double size)
    {
        drawing.PushTransform(new TranslateTransform(place.X, place.Y));
        drawing.PushTransform(new ScaleTransform(Adjust.Zoom, Adjust.Zoom));
        if (style.Shadow)
        {
            double step = size * 0.045;
            drawing.DrawText(Format(style, size, new SolidColorBrush(Color.FromArgb(190, 0, 0, 0))), new Point(step, step));
        }
        drawing.DrawText(Format(style, size, new SolidColorBrush(PictureDesign.ReadColor(style.Color, Colors.White))), new Point(0, 0));
        drawing.Pop();
        drawing.Pop();
    }

    private Size PlainSize(double width, double height)
    {
        if (Picture != null)
        {
            double scale = Math.Min(width / Picture.PixelWidth, height / Picture.PixelHeight);
            return new Size(Picture.PixelWidth * scale, Picture.PixelHeight * scale);
        }

        FormattedText text = Format(Text!, Math.Min(width, height) * TextHeight, Brushes.White);
        return new Size(Math.Max(1, text.WidthIncludingTrailingWhitespace), Math.Max(1, text.Height));
    }

    private static FormattedText Format(TextStyle style, double size, Brush brush)
    {
        FontFamily family = StoreFont.Family;
        if (style.Font == TextStyle.Narrow)
        {
            family = new FontFamily("Bahnschrift, Segoe UI");
        }
        else if (style.Font == TextStyle.Plain)
        {
            family = new FontFamily("Segoe UI");
        }

        Typeface typeface = new Typeface(
            family,
            FontStyles.Normal,
            style.Bold ? FontWeights.Bold : FontWeights.Normal,
            style.Font == TextStyle.Narrow ? FontStretches.Condensed : FontStretches.Normal
        );
        string shown = style.Text.Length == 0 ? " " : style.Text;
        FormattedText text = new FormattedText(shown, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, brush, 1.0);
        double wide = text.WidthIncludingTrailingWhitespace;
        text.MaxTextWidth = Math.Max(1, Math.Ceiling(wide) + 1);
        text.TextAlignment = TextAlignment.Center;
        return text;
    }
}

public class PictureDesign
{
    public const string StoreBackground = "store";
    public const string NoBackground = "none";
    public const string ColorBackground = "color";
    public const string PictureBackground = "picture";

    public List<PictureLayer> Layers { get; private set; } = new List<PictureLayer>();
    public string Background { get; set; } = StoreBackground;
    public string BackgroundColor { get; set; } = "#1C211F";
    public PictureLayer? BackgroundPicture { get; set; }

    public bool IsEmpty
    {
        get { return Layers.Count == 0 && Background != ColorBackground && Background != PictureBackground; }
    }

    public PictureDesign Copy()
    {
        PictureDesign copy = (PictureDesign)MemberwiseClone();
        copy.Layers = new List<PictureLayer>();
        foreach (PictureLayer layer in Layers)
        {
            copy.Layers.Add(layer.Copy());
        }
        copy.BackgroundPicture = BackgroundPicture?.Copy();
        return copy;
    }

    public void Draw(DrawingContext drawing, double width, double height, bool storeBackground)
    {
        Rect all = new Rect(0, 0, width, height);
        drawing.PushClip(new RectangleGeometry(all));
        if (Background == StoreBackground && storeBackground)
        {
            drawing.DrawRectangle(ImageTool.Backdrop(), null, all);
        }
        else if (Background == ColorBackground)
        {
            drawing.DrawRectangle(new SolidColorBrush(ReadColor(BackgroundColor, Colors.Black)), null, all);
        }
        else if (Background == PictureBackground && BackgroundPicture?.Picture != null)
        {
            BitmapSource picture = BackgroundPicture.Picture;
            drawing.DrawImage(picture, ImageTool.Place(picture.PixelWidth, picture.PixelHeight, width, height, true, new PictureAdjust()));
        }

        foreach (PictureLayer layer in Layers)
        {
            layer.Draw(drawing, width, height);
        }
        drawing.Pop();
    }

    public static Color ReadColor(string text, Color otherwise)
    {
        return TryReadColor(text, out Color color) ? color : otherwise;
    }

    public static bool TryReadColor(string text, out Color color)
    {
        string digits = text.Trim().TrimStart('#');
        if (digits.Length == 6 && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
        {
            color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }

        color = Colors.Black;
        return false;
    }
}
