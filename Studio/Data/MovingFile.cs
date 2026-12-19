using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ExpansionStore.App.Data;

public static class MovingFile
{
    public static byte[] BuildWebp(List<byte[]> pictures, int width, int height, int milliseconds)
    {
        MemoryStream content = new MemoryStream();
        content.Write(Encoding.ASCII.GetBytes("WEBP"));

        byte[] info = new byte[10];
        info[0] = 0x02;
        Write24(info, 4, width - 1);
        Write24(info, 7, height - 1);
        WriteRiff(content, "VP8X", info);
        WriteRiff(content, "ANIM", new byte[6]);

        foreach (byte[] picture in pictures)
        {
            byte[] inside = ReadWebpPicture(picture);
            byte[] frame = new byte[16 + inside.Length];
            Write24(frame, 6, width - 1);
            Write24(frame, 9, height - 1);
            Write24(frame, 12, milliseconds);
            frame[15] = 0x02;
            inside.CopyTo(frame, 16);
            WriteRiff(content, "ANMF", frame);
        }

        MemoryStream file = new MemoryStream();
        WriteRiff(file, "RIFF", content.ToArray());
        return file.ToArray();
    }

    private static byte[] ReadWebpPicture(byte[] file)
    {
        if (file.Length < 20 || Encoding.ASCII.GetString(file, 0, 4) != "RIFF" || Encoding.ASCII.GetString(file, 8, 4) != "WEBP")
        {
            throw new InvalidDataException("not a WebP picture");
        }

        MemoryStream kept = new MemoryStream();
        int at = 12;
        while (at + 8 <= file.Length)
        {
            string name = Encoding.ASCII.GetString(file, at, 4);
            int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(at + 4));
            if (length < 0 || length > file.Length - at - 8)
            {
                throw new InvalidDataException("a broken WebP picture");
            }
            if (name == "VP8 " || name == "VP8L" || name == "ALPH")
            {
                WriteRiff(kept, name, file.AsSpan(at + 8, length).ToArray());
            }
            at += 8 + length + length % 2;
        }

        if (kept.Length == 0)
        {
            throw new InvalidDataException("an empty WebP picture");
        }
        return kept.ToArray();
    }

    private static void WriteRiff(Stream into, string name, byte[] content)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(length, (uint)content.Length);
        into.Write(Encoding.ASCII.GetBytes(name));
        into.Write(length);
        into.Write(content);
        if (content.Length % 2 == 1)
        {
            into.WriteByte(0);
        }
    }

    private static void Write24(byte[] into, int at, int value)
    {
        into[at] = (byte)value;
        into[at + 1] = (byte)(value >> 8);
        into[at + 2] = (byte)(value >> 16);
    }

    public static void WritePng(string file, List<PoseFrame> frames, int milliseconds)
    {
        int width = frames[0].Width;
        int height = frames[0].Height;
        using FileStream stream = File.Create(file);
        stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = 6;
        WritePngPart(stream, "IHDR", header);

        byte[] control = new byte[8];
        BinaryPrimitives.WriteInt32BigEndian(control, frames.Count);
        WritePngPart(stream, "acTL", control);

        int number = 0;
        for (int i = 0; i < frames.Count; i++)
        {
            byte[] settings = new byte[26];
            BinaryPrimitives.WriteInt32BigEndian(settings, number);
            BinaryPrimitives.WriteInt32BigEndian(settings.AsSpan(4), width);
            BinaryPrimitives.WriteInt32BigEndian(settings.AsSpan(8), height);
            BinaryPrimitives.WriteUInt16BigEndian(settings.AsSpan(20), (ushort)milliseconds);
            BinaryPrimitives.WriteUInt16BigEndian(settings.AsSpan(22), 1000);
            WritePngPart(stream, "fcTL", settings);
            number++;

            byte[] packed = PackPixels(frames[i]);
            if (i == 0)
            {
                WritePngPart(stream, "IDAT", packed);
                continue;
            }

            byte[] numbered = new byte[packed.Length + 4];
            BinaryPrimitives.WriteInt32BigEndian(numbered, number);
            packed.CopyTo(numbered, 4);
            WritePngPart(stream, "fdAT", numbered);
            number++;
        }

        WritePngPart(stream, "IEND", Array.Empty<byte>());
    }

    private static byte[] PackPixels(PoseFrame frame)
    {
        int stride = frame.Width * 4;
        byte[] row = new byte[stride + 1];
        row[0] = 1;
        MemoryStream packed = new MemoryStream();
        using (ZLibStream zip = new ZLibStream(packed, CompressionLevel.Optimal, true))
        {
            for (int y = 0; y < frame.Height; y++)
            {
                int start = y * stride;
                for (int x = 0; x < stride; x++)
                {
                    int from = x;
                    if (x % 4 == 0)
                    {
                        from = x + 2;
                    }
                    else if (x % 4 == 2)
                    {
                        from = x - 2;
                    }
                    int left = x < 4 ? 0 : frame.Pixels[start + from - 4];
                    row[x + 1] = (byte)(frame.Pixels[start + from] - left);
                }
                zip.Write(row);
            }
        }
        return packed.ToArray();
    }

    private static void WritePngPart(Stream into, string name, byte[] content)
    {
        byte[] number = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, content.Length);
        into.Write(number);
        byte[] named = new byte[content.Length + 4];
        Encoding.ASCII.GetBytes(name).CopyTo(named, 0);
        content.CopyTo(named, 4);
        into.Write(named);
        BinaryPrimitives.WriteUInt32BigEndian(number, DesignFile.Check(named));
        into.Write(number);
    }
}
