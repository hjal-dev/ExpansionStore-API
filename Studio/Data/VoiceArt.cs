using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ExpansionStore.App.Data;

public class VoiceArt
{
    private const int SceneWidth = 2130;
    private const int SceneHeight = 1050;
    private const int ContentWidth = 1100;
    private const int SideMargin = 520;
    private const int TopMargin = 90;
    private const double NameWidth = 280;
    private const double LetterWeight = 0.052;
    private const double EdgeWeight = 0.005;
    private const double GlowStrength = 0.32;
    private const double Grain = 9;
    private const double Sharpness = 1.6;
    private const int FaceWidth = 380;
    private const int FaceHeight = 410;

    private static readonly Geometry Photo = Geometry.Parse("M1182,520 Q1360,516 1502,528 L1535,885 L1207,899 Z");
    private static readonly Geometry Tag = Geometry.Parse("M1337,784 L1417,782 L1424,788 L1424,806 L1339,808 Z");
    private static readonly Rect Face = new Rect(1170, 505, FaceWidth, FaceHeight);

    private readonly BitmapSource _scene;

    private VoiceArt(BitmapSource scene)
    {
        _scene = scene;
    }

    public static VoiceArt? Create(SptInstall install, bool bear, string photoFile, string name)
    {
        string url = bear ? "/files/shop/6ae20b142216f2f2b8069e72.webp" : "/files/shop/6ae20ac086e676a96d067b97.webp";
        BitmapSource? background = ImageTool.TryRead(install.FindStoreImage(url));
        BitmapSource? photo = ImageTool.TryRead(photoFile);
        if (background == null || photo == null)
        {
            return null;
        }

        StoreFont.Load(install.WebFolder);
        Color accent = bear ? Color.FromRgb(222, 74, 80) : Color.FromRgb(78, 164, 204);
        Color edge = bear ? Color.FromRgb(244, 118, 122) : Color.FromRgb(124, 200, 234);
        Color ink = Color.FromRgb(38, 24, 27);

        DrawingVisual card = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(card, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = card.RenderOpen())
        {
            drawing.PushTransform(new TranslateTransform(-Face.X, -Face.Y));
            DrawPhoto(drawing, photo);
            drawing.Pop();
        }

        DrawingVisual print = new DrawingVisual();
        using (DrawingContext drawing = print.RenderOpen())
        {
            drawing.PushTransform(new TranslateTransform(-Face.X, -Face.Y));
            drawing.DrawGeometry(new SolidColorBrush(accent), new Pen(new SolidColorBrush(edge), 1), Tag);
            DrawText(drawing, "VOICE PACK", 14, 0.95, 66, new Point(1380.5, 795), ink, ink);
            DrawText(
                drawing,
                name.ToUpperInvariant(),
                54.5,
                0.925,
                NameWidth,
                new Point(1379, 838),
                Color.FromRgb(182, 182, 178),
                Color.FromRgb(208, 211, 206)
            );
            drawing.Pop();
        }

        BitmapSource face = PrintOnCard(Render(card, FaceWidth, FaceHeight), Render(print, FaceWidth, FaceHeight), accent);

        DrawingVisual picture = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = picture.RenderOpen())
        {
            drawing.DrawImage(background, new Rect(0, 0, SceneWidth, SceneHeight));
            drawing.PushClip(Photo);
            drawing.DrawImage(face, Face);
            drawing.Pop();
            drawing.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(150, 8, 10, 11)), 3), Photo);
        }

        return new VoiceArt(Render(picture, SceneWidth, SceneHeight));
    }

    public string Save(int width, int height)
    {
        double scale = Math.Min((double)height / SceneHeight, (double)width / ContentWidth);
        DrawingVisual visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (DrawingContext drawing = visual.RenderOpen())
        {
            foreach (Slice row in Split(SceneHeight, height, scale, TopMargin))
            {
                foreach (Slice column in Split(SceneWidth, width, scale, SideMargin))
                {
                    CroppedBitmap part = new CroppedBitmap(_scene, new Int32Rect(column.From, row.From, column.FromLength, row.FromLength));
                    drawing.DrawImage(part, new Rect(column.To, row.To, column.ToLength, row.ToLength));
                }
            }
        }

        PngBitmapEncoder encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(visual, width, height)));
        Directory.CreateDirectory(ImageTool.WorkFolder);
        string file = Path.Combine(ImageTool.WorkFolder, "voice-" + Ids.NewId() + ".png");
        using FileStream output = File.Create(file);
        encoder.Save(output);
        return file;
    }

    private static void DrawPhoto(DrawingContext drawing, BitmapSource photo)
    {
        Rect area = new Rect(-172, -196, 344, 392);
        drawing.PushTransform(new MatrixTransform(1, -0.01, 0.079, 1, 1357, 708));
        drawing.DrawRectangle(Brushes.Black, null, area);
        Rect place = ImageTool.Place(photo.PixelWidth, photo.PixelHeight, area.Width, area.Height, true, new PictureAdjust());
        place.Offset(area.X, area.Y);
        drawing.DrawImage(photo, place);

        Color dark = Color.FromRgb(23, 27, 27);
        LinearGradientBrush fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(70, dark.R, dark.G, dark.B), 0));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(25, dark.R, dark.G, dark.B), 0.2));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(40, dark.R, dark.G, dark.B), 0.52));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(235, dark.R, dark.G, dark.B), 0.78));
        fade.GradientStops.Add(new GradientStop(dark, 1));
        drawing.DrawRectangle(fade, null, area);
        drawing.Pop();
    }

    private static void DrawText(
        DrawingContext drawing,
        string text,
        double size,
        double stretch,
        double maxWidth,
        Point center,
        Color color,
        Color edge
    )
    {
        Typeface typeface = new Typeface(StoreFont.Family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        SolidColorBrush brush = new SolidColorBrush(color);
        FormattedText line = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, brush, 1);
        double scale = Math.Min(1, maxWidth / (line.Width * stretch));
        double across = scale * stretch;
        drawing.PushTransform(new MatrixTransform(across, -0.032 * across, 0.07 * scale, scale, center.X, center.Y));
        Geometry letters = line.BuildGeometry(new Point(-line.Width / 2, -line.Height / 2));
        SolidColorBrush edgeBrush = new SolidColorBrush(edge);
        drawing.DrawGeometry(edgeBrush, new Pen(edgeBrush, size * LetterWeight), letters);
        drawing.PushClip(letters);
        drawing.DrawGeometry(brush, new Pen(edgeBrush, size * EdgeWeight), letters);
        drawing.Pop();
        drawing.Pop();
    }

    private static BitmapSource PrintOnCard(BitmapSource card, BitmapSource print, Color accent)
    {
        double[] surface = ReadPixels(card);
        double[] ink = ReadPixels(print);
        double[] glow = Blur(Blur(Blur(ink, 6), 6), 6);
        double[] light = new double[] { accent.B, accent.G, accent.R };
        Random random = new Random(1);
        for (int i = 0; i < surface.Length; i += 4)
        {
            double cover = ink[i + 3] / 255;
            double shine = glow[i + 3] / 255 * GlowStrength;
            double grain = (random.NextDouble() - 0.5) * Grain;
            for (int channel = 0; channel < 3; channel++)
            {
                double lit = surface[i + channel] + light[channel] * shine;
                surface[i + channel] = lit * (1 - cover) + ink[i + channel] + grain;
            }
        }

        double[] soft = Blur(surface, 1);
        double[] wide = Blur(soft, 1);
        byte[] pixels = new byte[surface.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            double value = i % 4 == 3 ? 255 : surface[i] * 0.5 + soft[i] * 0.5 + (soft[i] - wide[i]) * Sharpness;
            pixels[i] = (byte)Math.Clamp(value, 0, 255);
        }

        return BitmapSource.Create(FaceWidth, FaceHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, FaceWidth * 4);
    }

    private static double[] ReadPixels(BitmapSource picture)
    {
        byte[] pixels = new byte[FaceWidth * FaceHeight * 4];
        picture.CopyPixels(pixels, FaceWidth * 4, 0);
        return Array.ConvertAll(pixels, Convert.ToDouble);
    }

    private static double[] Blur(double[] pixels, int radius)
    {
        return BlurLines(BlurLines(pixels, radius, 4, FaceWidth), radius, FaceWidth * 4, FaceHeight);
    }

    private static double[] BlurLines(double[] pixels, int radius, int step, int length)
    {
        double[] blurred = new double[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            int place = i / step % length;
            int from = Math.Max(-radius, -place);
            int to = Math.Min(radius, length - 1 - place);
            double sum = 0;
            for (int offset = from; offset <= to; offset++)
            {
                sum += pixels[i + offset * step];
            }
            blurred[i] = sum / (to - from + 1);
        }
        return blurred;
    }

    private static BitmapSource Render(Visual visual, int width, int height)
    {
        RenderTargetBitmap rendered = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rendered.Render(visual);
        rendered.Freeze();
        return rendered;
    }

    private static List<Slice> Split(int source, int target, double scale, int margin)
    {
        List<Slice> slices = new List<Slice>();
        int drawn = (int)Math.Round(source * scale);
        if (drawn >= target)
        {
            int length = Math.Min(source, (int)Math.Round(target / scale));
            slices.Add(new Slice((source - length) / 2, length, 0, target));
            return slices;
        }

        int edge = (target - drawn) / 2 + (int)Math.Round(margin * scale);
        slices.Add(new Slice(0, margin, 0, edge));
        slices.Add(new Slice(margin, source - margin * 2, edge, target - edge * 2));
        slices.Add(new Slice(source - margin, margin, target - edge, edge));
        return slices;
    }

    private readonly record struct Slice(int From, int FromLength, int To, int ToLength);
}
