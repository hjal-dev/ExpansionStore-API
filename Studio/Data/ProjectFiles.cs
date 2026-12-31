using System.IO;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class ProjectFiles
{
    private static readonly JsonSerializerOptions Indented = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Save(TabProject project, string folder)
    {
        string imagesFolder = Path.Combine(folder, "images");
        Directory.CreateDirectory(imagesFolder);
        BringImages(project, folder, imagesFolder);

        foreach (ImageRef image in AllImages(project))
        {
            StoreImage(image, imagesFolder);
        }

        ProjectData data = Build(project);
        WriteJson(Path.Combine(folder, "content.json"), data.Content);
        WriteJson(Path.Combine(folder, "grants.json"), data.Grants);
        WriteJson(Path.Combine(folder, "addon.json"), data.Info);
        RemoveReplacedImages(project, imagesFolder, data.Content.ToJsonString());
        PictureKeeper.Save(project, folder);

        project.Folder = folder;
        project.RawContent = data.Content;
        project.RawGrants = data.Grants;
        project.RawInfo = data.Info;
        project.LoadedIds = CollectIds(project);
        project.LoadedParts = CollectParts(project);
    }

    public static ProjectData Build(TabProject project)
    {
        ProjectData data = new ProjectData();
        data.Content = BuildContent(project);
        data.Grants = BuildGrants(project);
        data.Info = (JsonObject)project.RawInfo.DeepClone();
        data.Info["schemaVersion"] = 1;
        data.Info["id"] = project.Id;
        data.Info["name"] = project.Name;
        data.Info["author"] = project.Author;
        data.Info["version"] = project.Version;
        data.Info["description"] = project.Description;
        data.Info["requiresStoreVersion"] = project.RequiresStoreVersion;
        return data;
    }

    public static List<ImageRef> AllImages(TabProject project)
    {
        List<ImageRef> images = new List<ImageRef>();
        foreach (TabModel tab in project.Tabs)
        {
            AddImage(images, tab.Icon);
            AddImage(images, tab.SelectedIcon);
            AddImage(images, tab.Background);
            foreach (OfferModel offer in tab.Offers)
            {
                AddImage(images, offer.Card);
                AddImage(images, offer.Wide);
                AddImage(images, offer.Purchase);
                AddImage(images, offer.Moving);
                images.AddRange(offer.MorePictures);
                images.AddRange(offer.BearVoicePreviews);
                images.AddRange(offer.UsecVoicePreviews);
                foreach (PartLine part in offer.Parts)
                {
                    AddImage(images, part.Picture);
                }
            }
        }

        return images;
    }

    private static void AddImage(List<ImageRef> images, ImageRef? image)
    {
        if (image != null)
        {
            images.Add(image);
        }
    }

    private static void BringImages(TabProject project, string folder, string imagesFolder)
    {
        if (project.Folder == null || string.Equals(project.Folder, folder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string oldImages = Path.Combine(project.Folder, "images");
        if (!Directory.Exists(oldImages))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(oldImages))
        {
            File.Copy(file, Path.Combine(imagesFolder, Path.GetFileName(file)), true);
        }

        foreach (ImageRef image in AllImages(project))
        {
            if (image.File != null && string.Equals(Path.GetDirectoryName(image.File), oldImages, StringComparison.OrdinalIgnoreCase))
            {
                image.File = Path.Combine(imagesFolder, Path.GetFileName(image.File));
            }
        }
    }

    private static void StoreImage(ImageRef image, string imagesFolder)
    {
        if (!image.Pending || image.File == null)
        {
            return;
        }

        string target = Path.Combine(imagesFolder, image.Id + Path.GetExtension(image.File));
        if (!File.Exists(target))
        {
            File.Copy(image.File, target);
        }
        image.File = target;
        image.Pending = false;
    }

    private static void RemoveReplacedImages(TabProject project, string imagesFolder, string written)
    {
        foreach (string id in project.LoadedImages)
        {
            if (written.Contains(id, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (string file in Directory.GetFiles(imagesFolder, id + ".*"))
            {
                Directory.CreateDirectory(ImageTool.WorkFolder);
                File.Move(file, Path.Combine(ImageTool.WorkFolder, Path.GetFileName(file)), true);
            }
        }

        project.LoadedImages.Clear();
        foreach (ImageRef image in AllImages(project))
        {
            if (image.File != null && string.Equals(Path.GetDirectoryName(image.File), imagesFolder, StringComparison.OrdinalIgnoreCase))
            {
                project.LoadedImages.Add(Path.GetFileNameWithoutExtension(image.File));
            }
        }
    }

    private static HashSet<string> CollectIds(TabProject project)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (TabModel tab in project.Tabs)
        {
            if (!tab.IsPlacement)
            {
                ids.Add(tab.Id);
                if (tab.PageId != null)
                {
                    ids.Add(tab.PageId);
                }
            }

            foreach (OfferModel offer in tab.Offers)
            {
                if (!offer.Linked)
                {
                    ids.Add(offer.Id);
                }
            }
        }

        return ids;
    }

    private static HashSet<string> CollectParts(TabProject project)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (TabModel tab in project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                foreach (PartLine part in offer.Parts)
                {
                    if (!part.Linked)
                    {
                        ids.Add(part.OfferId);
                    }
                }
            }
        }

        return ids;
    }

    public static void ExportAddon(TabProject project, SptInstall install, string zipPath, bool insideMod)
    {
        if (project.Folder == null)
        {
            throw new InvalidOperationException("Save the add-on first.");
        }

        string prefix = "expansion-store/";
        if (!insideMod)
        {
            string server = install.ServerPrefix.Length > 0 ? install.ServerPrefix + "/" : "";
            prefix = server + "user/mods/ExpansionStore/addons/" + project.Id + "/";
        }

        string temporary = zipPath + ".tmp";
        try
        {
            using (FileStream stream = File.Create(temporary))
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                foreach (string file in Directory.GetFiles(project.Folder, "*", SearchOption.AllDirectories))
                {
                    string relative = Path.GetRelativePath(project.Folder, file).Replace('\\', '/');
                    if (relative.StartsWith(PictureKeeper.FolderName + "/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    zip.CreateEntryFromFile(file, prefix + relative);
                }
            }

            File.Move(temporary, zipPath, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static JsonArray Texts(List<string> texts)
    {
        JsonArray list = new JsonArray();
        foreach (string text in texts)
        {
            list.Add(text);
        }

        return list;
    }

    private static void SetOrRemove(JsonObject target, string name, JsonNode? value, bool keep)
    {
        if (keep)
        {
            target[name] = value;
        }
        else
        {
            target.Remove(name);
        }
    }

    private static void AddIfMissing(JsonObject target, string name, JsonNode? value)
    {
        if (!target.ContainsKey(name))
        {
            target[name] = value;
        }
    }

    internal static string Localised(JsonObject english, JsonObject entry, string keyName)
    {
        string key = ItemTrees.Text(entry, keyName);
        return english.ContainsKey(key) ? ItemTrees.Text(english, key) : key;
    }

    internal static Dictionary<string, JsonObject> IndexById(JsonArray? list)
    {
        Dictionary<string, JsonObject> index = new Dictionary<string, JsonObject>();
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is JsonObject item)
            {
                index[ItemTrees.Text(item, "id")] = item;
            }
        }

        return index;
    }

    internal static int Number(JsonObject? item, string name, int fallback)
    {
        if (
            item != null
            && item[name] is JsonNode node
            && node.GetValueKind() == JsonValueKind.Number
            && double.TryParse(
                node.ToJsonString(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double number
            )
        )
        {
            return (int)number;
        }

        return fallback;
    }

    internal static bool Flag(JsonObject item, string name)
    {
        return item[name] is JsonNode node && node.GetValueKind() == JsonValueKind.True;
    }

    private static void WriteJson(string path, JsonObject value)
    {
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, value.ToJsonString(Indented));
        File.Move(temporary, path, true);
    }
}
