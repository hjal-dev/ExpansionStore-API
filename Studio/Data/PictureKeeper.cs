using System.IO;
using System.Text.Json;

namespace ExpansionStore.App.Data;

public class KeptPicture
{
    public string File { get; set; } = "";
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }
    public bool Whole { get; set; }
}

public static class PictureKeeper
{
    public const string FolderName = "originals";

    public static void Save(TabProject project, string folder)
    {
        string kept = Path.Combine(folder, FolderName);
        Dictionary<string, KeptPicture> list = new Dictionary<string, KeptPicture>();
        Dictionary<string, string> copied = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ImageRef image in ProjectFiles.AllImages(project))
        {
            if (image.Source == null || !System.IO.File.Exists(image.Source))
            {
                continue;
            }

            if (!copied.TryGetValue(image.Source, out string? name))
            {
                Directory.CreateDirectory(kept);
                bool inside = string.Equals(
                    Path.GetDirectoryName(Path.GetFullPath(image.Source)),
                    Path.GetFullPath(kept),
                    StringComparison.OrdinalIgnoreCase
                );
                name = inside ? Path.GetFileName(image.Source) : image.Id + Path.GetExtension(image.Source);
                if (!inside)
                {
                    System.IO.File.Copy(image.Source, Path.Combine(kept, name), true);
                }
                copied[image.Source] = name;
            }

            PictureAdjust adjust = image.Adjust;
            list[image.Id] = new KeptPicture
            {
                File = name,
                Zoom = adjust.Zoom,
                X = adjust.X,
                Y = adjust.Y,
                Whole = image.Whole,
            };
        }

        if (!Directory.Exists(kept))
        {
            return;
        }

        foreach (ImageRef image in ProjectFiles.AllImages(project))
        {
            if (list.TryGetValue(image.Id, out KeptPicture? picture))
            {
                image.Source = Path.Combine(kept, picture.File);
            }
        }

        HashSet<string> used = new HashSet<string>(copied.Values, StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.GetFiles(kept))
        {
            string name = Path.GetFileName(file);
            if (name != "pictures.json" && !used.Contains(name))
            {
                Directory.CreateDirectory(ImageTool.WorkFolder);
                System.IO.File.Move(file, Path.Combine(ImageTool.WorkFolder, "original-" + name), true);
            }
        }

        string listFile = Path.Combine(kept, "pictures.json");
        System.IO.File.WriteAllText(listFile + ".tmp", JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true }));
        System.IO.File.Move(listFile + ".tmp", listFile, true);
    }

    public static Dictionary<string, string> Read(string folder)
    {
        Dictionary<string, string> originals = new Dictionary<string, string>();
        string kept = Path.Combine(folder, FolderName);
        string listFile = Path.Combine(kept, "pictures.json");
        if (!System.IO.File.Exists(listFile))
        {
            return originals;
        }

        Dictionary<string, KeptPicture>? list = null;
        try
        {
            list = JsonSerializer.Deserialize<Dictionary<string, KeptPicture>>(System.IO.File.ReadAllText(listFile));
        }
        catch (JsonException) { }

        if (list == null)
        {
            return originals;
        }

        foreach (KeyValuePair<string, KeptPicture> entry in list)
        {
            string file = Path.Combine(kept, entry.Value.File);
            if (!System.IO.File.Exists(file))
            {
                continue;
            }

            originals[entry.Key] = file;
            if (entry.Value.Whole)
            {
                ImageRef.WholeIds.Add(entry.Key);
            }
            PictureAdjust adjust = new PictureAdjust
            {
                Zoom = entry.Value.Zoom,
                X = entry.Value.X,
                Y = entry.Value.Y,
            };
            if (!adjust.IsPlain)
            {
                ImageRef.Adjusts[entry.Key] = adjust;
            }
        }

        return originals;
    }
}
