using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace ExpansionStore.App.Data;

public class SavedLayer
{
    public string Name { get; set; } = "";
    public string Image { get; set; } = "";
    public TextStyle? Text { get; set; }
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }
    public double Rotation { get; set; }
    public double Opacity { get; set; } = 1;
    public bool Flip { get; set; }
}

public class SavedDesign
{
    public int Version { get; set; } = 1;
    public string Background { get; set; } = PictureDesign.StoreBackground;
    public string BackgroundColor { get; set; } = "";
    public SavedLayer? BackgroundPicture { get; set; }
    public List<SavedLayer> Layers { get; set; } = new List<SavedLayer>();
}

public static class DesignFile
{
    private const string ChunkName = "esPd";
    private const string ListName = "design.json";
    private const int HeaderLength = 8;

    public static byte[] AddTo(byte[] png, PictureDesign design)
    {
        byte[] content = Pack(design);
        byte[] named = new byte[4 + content.Length];
        Encoding.ASCII.GetBytes(ChunkName).CopyTo(named, 0);
        content.CopyTo(named, 4);

        int end = png.Length - 12;
        MemoryStream result = new MemoryStream();
        result.Write(png, 0, end);
        WriteNumber(result, (uint)content.Length);
        result.Write(named);
        WriteNumber(result, Check(named));
        result.Write(png, end, 12);
        return result.ToArray();
    }

    public static bool HasDesign(string? file)
    {
        if (file == null || !File.Exists(file))
        {
            return false;
        }

        try
        {
            using FileStream stream = File.OpenRead(file);
            return Find(stream) > 0;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static PictureDesign? Read(string? file)
    {
        if (file == null || !File.Exists(file))
        {
            return null;
        }

        try
        {
            using FileStream stream = File.OpenRead(file);
            int length = Find(stream);
            if (length <= 0)
            {
                return null;
            }

            byte[] content = new byte[length];
            stream.ReadExactly(content);
            return Unpack(content);
        }
        catch (Exception error)
            when (error is IOException
                || error is UnauthorizedAccessException
                || error is InvalidDataException
                || error is JsonException
                || error is NotSupportedException
                || error is FormatException
            )
        {
            return null;
        }
    }

    private static int Find(FileStream stream)
    {
        byte[] header = new byte[HeaderLength];
        if (
            stream.Length < HeaderLength
            || stream.ReadAtLeast(header, HeaderLength, false) < HeaderLength
            || header[1] != 'P'
            || header[2] != 'N'
        )
        {
            return 0;
        }

        while (stream.Position + HeaderLength <= stream.Length)
        {
            stream.ReadExactly(header);
            long length = BinaryPrimitives.ReadUInt32BigEndian(header);
            if (stream.Position + length + 4 > stream.Length)
            {
                return 0;
            }
            if (Encoding.ASCII.GetString(header, 4, 4) == ChunkName)
            {
                return (int)length;
            }
            stream.Seek(length + 4, SeekOrigin.Current);
        }
        return 0;
    }

    private static byte[] Pack(PictureDesign design)
    {
        SavedDesign saved = new SavedDesign();
        saved.Background = design.Background;
        saved.BackgroundColor = design.BackgroundColor;
        List<byte[]> images = new List<byte[]>();
        if (design.BackgroundPicture != null && design.Background == PictureDesign.PictureBackground)
        {
            saved.BackgroundPicture = Save(design.BackgroundPicture, images);
        }
        foreach (PictureLayer layer in design.Layers)
        {
            saved.Layers.Add(Save(layer, images));
        }

        MemoryStream result = new MemoryStream();
        using (ZipArchive zip = new ZipArchive(result, ZipArchiveMode.Create, true))
        {
            Write(zip, ListName, JsonSerializer.SerializeToUtf8Bytes(saved), CompressionLevel.Optimal);
            for (int i = 0; i < images.Count; i++)
            {
                Write(zip, "image" + i, images[i], CompressionLevel.NoCompression);
            }
        }
        return result.ToArray();
    }

    private static SavedLayer Save(PictureLayer layer, List<byte[]> images)
    {
        SavedLayer saved = new SavedLayer();
        saved.Name = layer.Name;
        saved.Text = layer.Text;
        saved.Zoom = layer.Adjust.Zoom;
        saved.X = layer.Adjust.X;
        saved.Y = layer.Adjust.Y;
        saved.Rotation = layer.Rotation;
        saved.Opacity = layer.Opacity;
        saved.Flip = layer.Flip;
        if (layer.Data != null)
        {
            int index = images.IndexOf(layer.Data);
            if (index < 0)
            {
                index = images.Count;
                images.Add(layer.Data);
            }
            saved.Image = "image" + index;
        }
        return saved;
    }

    private static PictureDesign Unpack(byte[] content)
    {
        using ZipArchive zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
        SavedDesign saved = JsonSerializer.Deserialize<SavedDesign>(ReadEntry(zip, ListName)) ?? new SavedDesign();
        PictureDesign design = new PictureDesign();
        design.Background = saved.Background;
        design.BackgroundColor = saved.BackgroundColor;
        Dictionary<string, byte[]> images = new Dictionary<string, byte[]>();
        if (saved.BackgroundPicture != null)
        {
            design.BackgroundPicture = Load(zip, saved.BackgroundPicture, images);
        }
        foreach (SavedLayer layer in saved.Layers)
        {
            design.Layers.Add(Load(zip, layer, images));
        }
        return design;
    }

    private static PictureLayer Load(ZipArchive zip, SavedLayer saved, Dictionary<string, byte[]> images)
    {
        PictureLayer layer;
        if (saved.Text != null)
        {
            layer = PictureLayer.FromText(saved.Text);
        }
        else
        {
            if (!images.TryGetValue(saved.Image, out byte[]? data))
            {
                data = ReadEntry(zip, saved.Image);
                images[saved.Image] = data;
            }
            layer = PictureLayer.FromBytes(data, saved.Name);
        }

        layer.Adjust = new PictureAdjust
        {
            Zoom = saved.Zoom,
            X = saved.X,
            Y = saved.Y,
        };
        layer.Rotation = saved.Rotation;
        layer.Opacity = saved.Opacity;
        layer.Flip = saved.Flip;
        return layer;
    }

    private static byte[] ReadEntry(ZipArchive zip, string name)
    {
        ZipArchiveEntry entry = zip.GetEntry(name) ?? throw new InvalidDataException(name + " is missing");
        using Stream stream = entry.Open();
        MemoryStream content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }

    private static void Write(ZipArchive zip, string name, byte[] content, CompressionLevel level)
    {
        using Stream stream = zip.CreateEntry(name, level).Open();
        stream.Write(content);
    }

    private static void WriteNumber(Stream into, uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        into.Write(bytes);
    }

    public static uint Check(byte[] content)
    {
        uint check = 0xFFFFFFFF;
        foreach (byte part in content)
        {
            check ^= part;
            for (int i = 0; i < 8; i++)
            {
                check = (check & 1) == 1 ? (check >> 1) ^ 0xEDB88320 : check >> 1;
            }
        }
        return ~check;
    }
}
