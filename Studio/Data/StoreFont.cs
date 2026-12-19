using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;

namespace ExpansionStore.App.Data;

public static class StoreFont
{
    public const string FamilyName = "Expansion Store Text";

    private const string Fallback = "Bahnschrift, Segoe UI";
    private const uint NameTag = 0x6E616D65;

    public static FontFamily Family { get; private set; } = new FontFamily(Fallback);

    public static bool IsLoaded { get; private set; }

    public static void Load(string websiteFolder)
    {
        if (IsLoaded)
        {
            return;
        }

        try
        {
            string shop = Path.Combine(websiteFolder, "shop");
            string[] found = Directory.Exists(shop) ? Directory.GetFiles(shop, "Bender-*.woff") : Array.Empty<string>();
            if (found.Length == 0)
            {
                return;
            }

            string folder = Path.Combine(AppSettings.Folder, "fonts");
            string file = Path.Combine(folder, "store.ttf");
            if (!File.Exists(file))
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(file, Unpack(File.ReadAllBytes(found[0])));
            }

            foreach (FontFamily family in Fonts.GetFontFamilies(new Uri(file)))
            {
                if (family.Source.EndsWith("#" + FamilyName, StringComparison.Ordinal))
                {
                    Family = family;
                    IsLoaded = true;
                }
            }
        }
        catch (Exception error)
            when (error is IOException
                || error is UnauthorizedAccessException
                || error is InvalidDataException
                || error is ArgumentException
            )
        {
            Family = new FontFamily(Fallback);
        }
    }

    public static byte[] Unpack(byte[] packed)
    {
        if (packed.Length < 44 || Number(packed, 0) != 0x774F4646)
        {
            throw new InvalidDataException("not a woff font");
        }

        int count = BinaryPrimitives.ReadUInt16BigEndian(packed.AsSpan(12));
        List<uint> tags = new List<uint>();
        List<byte[]> tables = new List<byte[]>();
        for (int i = 0; i < count; i++)
        {
            int entry = 44 + i * 20;
            uint tag = Number(packed, entry);
            int offset = (int)Number(packed, entry + 4);
            int packedLength = (int)Number(packed, entry + 8);
            int length = (int)Number(packed, entry + 12);
            byte[] table = new byte[length];
            if (packedLength < length)
            {
                using ZLibStream stream = new ZLibStream(new MemoryStream(packed, offset, packedLength), CompressionMode.Decompress);
                stream.ReadExactly(table);
            }
            else
            {
                Array.Copy(packed, offset, table, 0, length);
            }

            tags.Add(tag);
            tables.Add(tag == NameTag ? MakeNames() : table);
        }

        return Join(Number(packed, 4), tags, tables);
    }

    private static byte[] Join(uint flavor, List<uint> tags, List<byte[]> tables)
    {
        int power = 1;
        int shift = 0;
        while (power * 2 <= tags.Count)
        {
            power *= 2;
            shift++;
        }

        MemoryStream font = new MemoryStream();
        WriteNumber(font, flavor);
        WriteShort(font, tags.Count);
        WriteShort(font, power * 16);
        WriteShort(font, shift);
        WriteShort(font, (tags.Count - power) * 16);
        int place = 12 + tags.Count * 16;
        for (int i = 0; i < tags.Count; i++)
        {
            WriteNumber(font, tags[i]);
            WriteNumber(font, Sum(tables[i]));
            WriteNumber(font, (uint)place);
            WriteNumber(font, (uint)tables[i].Length);
            place += (tables[i].Length + 3) / 4 * 4;
        }

        foreach (byte[] table in tables)
        {
            font.Write(table);
            while (font.Length % 4 != 0)
            {
                font.WriteByte(0);
            }
        }
        return font.ToArray();
    }

    private static byte[] MakeNames()
    {
        int[] ids = new int[] { 1, 2, 4, 6 };
        string[] texts = new string[] { FamilyName, "Regular", FamilyName, "ExpansionStoreText" };
        MemoryStream names = new MemoryStream();
        MemoryStream letters = new MemoryStream();
        WriteShort(names, 0);
        WriteShort(names, ids.Length);
        WriteShort(names, 6 + ids.Length * 12);
        for (int i = 0; i < ids.Length; i++)
        {
            byte[] text = Encoding.BigEndianUnicode.GetBytes(texts[i]);
            WriteShort(names, 3);
            WriteShort(names, 1);
            WriteShort(names, 0x409);
            WriteShort(names, ids[i]);
            WriteShort(names, text.Length);
            WriteShort(names, (int)letters.Length);
            letters.Write(text);
        }
        names.Write(letters.ToArray());
        return names.ToArray();
    }

    private static uint Number(byte[] source, int at)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(source.AsSpan(at));
    }

    private static uint Sum(byte[] table)
    {
        uint sum = 0;
        for (int i = 0; i < table.Length; i++)
        {
            sum += (uint)table[i] << (24 - i % 4 * 8);
        }
        return sum;
    }

    private static void WriteNumber(Stream into, uint value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        into.Write(bytes);
    }

    private static void WriteShort(Stream into, int value)
    {
        byte[] bytes = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)value);
        into.Write(bytes);
    }
}
