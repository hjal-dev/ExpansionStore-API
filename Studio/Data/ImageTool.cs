using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExpansionStore.App.Data;

public static class ImageTool
{
    public static string WorkFolder { get; } = Path.Combine(Path.GetTempPath(), "ExpansionStoreAPI", Guid.NewGuid().ToString("N"));

    public static BitmapSource Read(string file, int decodeWidth = 0)
    {
        BitmapImage image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        if (decodeWidth > 0)
        {
            image.DecodePixelWidth = decodeWidth;
        }
        image.UriSource = new Uri(file);
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static BitmapSource? TryRead(string? file, int decodeWidth = 0)
    {
        if (file == null || !File.Exists(file))
        {
            return null;
        }

        try
        {
            return Read(file, decodeWidth);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static ImageRef MakeCard(string source, int width, int height, bool crop)
    {
        return Make(source, width, height, crop, true, new PictureAdjust());
    }

    public static ImageRef MakeCard(string source, int width, int height, bool crop, PictureAdjust adjust)
    {
        ImageRef image = Make(source, width, height, crop, true, adjust);
        if (!adjust.IsPlain)
        {
            ImageRef.Adjusts[image.Id] = adjust;
        }
        return image;
    }

    public static Rect Place(double pictureWidth, double pictureHeight, double width, double height, bool crop, PictureAdjust adjust)
    {
        double scaleX = width / pictureWidth;
        double scaleY = height / pictureHeight;
        double scale = (crop ? Math.Max(scaleX, scaleY) : Math.Min(scaleX, scaleY)) * adjust.Zoom;
        double drawnWidth = pictureWidth * scale;
        double drawnHeight = pictureHeight * scale;
        return new Rect(
            (width - drawnWidth) / 2 + adjust.X * width,
            (height - drawnHeight) / 2 + adjust.Y * height,
            drawnWidth,
            drawnHeight
        );
    }

    public static BitmapSource Grey(BitmapSource picture)
    {
        FormatConvertedBitmap converted = new FormatConvertedBitmap(picture, PixelFormats.Bgra32, null, 0);
        int stride = converted.PixelWidth * 4;
        byte[] pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            double light = (pixels[i] * 0.0722 + pixels[i + 1] * 0.7152 + pixels[i + 2] * 0.2126) / 255;
            light = (light * 0.88 - 0.5) * 1.05 + 0.5;
            byte value = (byte)(Math.Clamp(light, 0, 1) * 255);
            pixels[i] = value;
            pixels[i + 1] = value;
            pixels[i + 2] = value;
        }

        BitmapSource grey = BitmapSource.Create(
            converted.PixelWidth,
            converted.PixelHeight,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            pixels,
            stride
        );
        grey.Freeze();
        return grey;
    }

    public static ImageRef MakeIcon(string source)
    {
        return Make(source, CardShape.IconSize, CardShape.IconSize, false, false, new PictureAdjust());
    }

    public static ImageRef MakeSelectedIcon(string source)
    {
        BitmapSource picture = Read(source);
        double scale = Math.Min((double)CardShape.IconSize / picture.PixelWidth, (double)CardShape.IconSize / picture.PixelHeight);
        double width = picture.PixelWidth * scale;
        double height = picture.PixelHeight * scale;
        Rect target = new Rect((CardShape.IconSize - width) / 2, (CardShape.IconSize - height) / 2, width, height);

        ImageBrush mask = new ImageBrush(picture);
        DrawingVisual visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = visual.RenderOpen())
        {
            drawing.PushOpacityMask(mask);
            drawing.DrawRectangle(Brushes.Black, null, target);
            drawing.Pop();
        }

        ImageRef image = Write(visual, CardShape.IconSize, CardShape.IconSize, false);
        image.Source = source;
        return image;
    }

    private static ImageRef Make(string source, int width, int height, bool crop, bool backdrop, PictureAdjust adjust)
    {
        BitmapSource picture = Read(source);
        Rect target = Place(picture.PixelWidth, picture.PixelHeight, width, height, crop, adjust);

        DrawingVisual visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = visual.RenderOpen())
        {
            if (backdrop)
            {
                drawing.DrawRectangle(Backdrop(), null, new Rect(0, 0, width, height));
            }
            drawing.DrawImage(picture, target);
        }

        ImageRef image = Write(visual, width, height, backdrop);
        image.Source = source;
        return image;
    }

    public static string MakeDesign(PictureDesign design, int width, int height, bool storeBackground, bool keepLayers)
    {
        DrawingVisual visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = visual.RenderOpen())
        {
            design.Draw(drawing, width, height, storeBackground);
        }

        RenderTargetBitmap rendered = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rendered.Render(visual);
        PngBitmapEncoder encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rendered));
        MemoryStream stream = new MemoryStream();
        encoder.Save(stream);
        byte[] png = stream.ToArray();

        Directory.CreateDirectory(WorkFolder);
        string file = Path.Combine(WorkFolder, "made-" + Ids.NewId() + ".png");
        File.WriteAllBytes(file, keepLayers ? DesignFile.AddTo(png, design) : png);
        return file;
    }

    public static ImageRef MakeCardBackdrop(int width, int height)
    {
        DrawingVisual visual = new DrawingVisual();
        using (DrawingContext drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Backdrop(), null, new Rect(0, 0, width, height));
        }
        return Write(visual, width, height, true);
    }

    public static ImageRef MakePlainCard(string text, int width, int height)
    {
        DrawingVisual visual = new DrawingVisual();
        using (DrawingContext drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Backdrop(), null, new Rect(0, 0, width, height));

            Typeface typeface = new Typeface(
                new FontFamily("Bahnschrift, Segoe UI"),
                FontStyles.Normal,
                FontWeights.Bold,
                FontStretches.Condensed
            );
            Brush ink = new SolidColorBrush(Color.FromArgb(150, 197, 195, 178));
            FormattedText label = new FormattedText(
                text.ToUpperInvariant(),
                System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                Math.Min(width, height) * 0.13,
                ink,
                1.0
            );
            label.MaxTextWidth = width * 0.8;
            label.MaxTextHeight = height * 0.6;
            label.TextAlignment = TextAlignment.Center;
            label.Trimming = TextTrimming.WordEllipsis;
            drawing.DrawText(label, new Point(width * 0.1, (height - label.Height) / 2));
        }

        return Write(visual, width, height, true);
    }

    public static Brush Backdrop()
    {
        RadialGradientBrush brush = new RadialGradientBrush(Color.FromRgb(58, 60, 56), Color.FromRgb(16, 17, 16));
        brush.RadiusX = 0.75;
        brush.RadiusY = 0.85;
        brush.Freeze();
        return brush;
    }

    private static ImageRef Write(DrawingVisual visual, int width, int height, bool opaque)
    {
        RenderTargetBitmap rendered = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rendered.Render(visual);

        BitmapEncoder encoder = new PngBitmapEncoder();
        if (opaque)
        {
            JpegBitmapEncoder jpeg = new JpegBitmapEncoder();
            jpeg.QualityLevel = 92;
            encoder = jpeg;
        }
        encoder.Frames.Add(BitmapFrame.Create(rendered));

        Directory.CreateDirectory(WorkFolder);
        string id = Ids.NewId();
        string file = Path.Combine(WorkFolder, id + (opaque ? ".jpg" : ".png"));
        using (FileStream stream = File.Create(file))
        {
            encoder.Save(stream);
        }

        ImageRef image = new ImageRef();
        image.Url = "/files/shop/" + id + ".webp";
        image.File = file;
        image.Pending = true;
        return image;
    }

    public static void CleanUp()
    {
        try
        {
            if (Directory.Exists(WorkFolder))
            {
                Directory.Delete(WorkFolder, true);
            }
        }
        catch (IOException)
        {
            return;
        }
    }
}
