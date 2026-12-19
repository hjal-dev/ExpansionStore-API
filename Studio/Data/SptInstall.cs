using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class AppSettings
{
    public bool CompactSidebar { get; set; }
    public string GameFolder { get; set; } = "";

    public List<string> HiddenItemTypes { get; set; } = new List<string>();
    public List<string> HiddenItemCategories { get; set; } = new List<string>();
    public List<string> HiddenItemSources { get; set; } = new List<string>();
    public string ExportFolder { get; set; } = "";
    public string InterfaceFont { get; set; } = "";
    public string WindowBackground { get; set; } = "";
    public string PanelBackground { get; set; } = "";
    public string TextColor { get; set; } = "";
    public string Accent { get; set; } = "";
    public Dictionary<string, string> Shortcuts { get; set; } = new Dictionary<string, string>();
    public string Author { get; set; } = "";

    public bool ZoomedIn { get; set; }

    public bool GuideSeen { get; set; }

    public int GuideStep { get; set; }

    public bool PictureGuideSeen { get; set; }

    public static string Folder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ExpansionStoreAPI");

    private static string SettingsPath
    {
        get { return Path.Combine(Folder, "settings.json"); }
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
            }
        }
        catch (Exception)
        {
            return new AppSettings();
        }

        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this));
    }
}

public class ExportedArt
{
    public const string ItemShape = "Item";

    public string File { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string ItemId { get; set; } = "";
    public string Shape { get; set; } = "";
    public DateTime Time { get; set; }
}

public class SavedBuild
{
    public string Id { get; set; } = "";
    public string Root { get; set; } = "";
    public string Name { get; set; } = "";
    public string Profile { get; set; } = "";
    public bool IsEquipment { get; set; }
    public JsonArray Items { get; set; } = new JsonArray();
}

public class SptInstall
{
    private Dictionary<string, string>? _storeImages;
    private Dictionary<string, string> _codePictures = new Dictionary<string, string>();

    private SptInstall(string gameFolder, string serverFolder, string serverPrefix)
    {
        GameFolder = gameFolder;
        ServerFolder = serverFolder;
        ServerPrefix = serverPrefix;
    }

    public string GameFolder { get; }

    public string ServerFolder { get; }

    public string ServerPrefix { get; }

    public string ModFolder
    {
        get { return Path.Combine(ServerFolder, "user", "mods", "ExpansionStore"); }
    }

    public string ExtensionsFolder
    {
        get { return Path.Combine(ModFolder, "store", "extensions"); }
    }

    public string SnapshotPath
    {
        get { return Path.Combine(ModFolder, "api", "snapshot.json"); }
    }

    public string StorePagePath
    {
        get { return Path.Combine(ModFolder, "api", "storepage.json"); }
    }

    public string WebFolder
    {
        get { return Path.Combine(ModFolder, "wwwroot"); }
    }

    public bool HasStoreFiles
    {
        get
        {
            return File.Exists(Path.Combine(WebFolder, "css", "expansions-shop.css"))
                && Directory.Exists(Path.Combine(ModFolder, "store", "images"));
        }
    }

    public string OverridesPath
    {
        get { return Path.Combine(ModFolder, "addon-overrides.json"); }
    }

    public string ExportsFolder
    {
        get { return Path.Combine(GameFolder, "BepInEx", "plugins", "ExpansionStore", "exports"); }
    }

    public string StudioFolder
    {
        get { return Path.Combine(ExportsFolder, "studio"); }
    }

    public string SpinsFolder
    {
        get { return Path.Combine(StudioFolder, "spins"); }
    }

    public static SptInstall? Find(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return null;
        }

        DirectoryInfo? current = new DirectoryInfo(folder);
        while (current != null)
        {
            string[] prefixes = new string[] { "SPT_Runtime", "SPT", "" };
            foreach (string prefix in prefixes)
            {
                string server = Path.Combine(current.FullName, prefix);
                if (Directory.Exists(Path.Combine(server, "user", "mods", "ExpansionStore")))
                {
                    if (prefix.Length == 0 && (current.Name == "SPT_Runtime" || current.Name == "SPT") && current.Parent != null)
                    {
                        return new SptInstall(current.Parent.FullName, current.FullName, current.Name);
                    }

                    return new SptInstall(current.FullName, server, prefix);
                }
            }

            current = current.Parent;
        }

        return null;
    }

    public void UsePictures(Dictionary<string, string> pictures)
    {
        _codePictures = pictures;
    }

    public string? FindStoreImage(string url)
    {
        if (_storeImages == null)
        {
            _storeImages = new Dictionary<string, string>();
            AddImages(Path.Combine(ModFolder, "store", "images"));
            if (Directory.Exists(ExtensionsFolder))
            {
                foreach (string extension in Directory.GetDirectories(ExtensionsFolder))
                {
                    AddImages(Path.Combine(extension, "images"));
                }
            }
        }

        string id = Path.GetFileNameWithoutExtension(url);
        if (_storeImages.TryGetValue(id, out string? file) && File.Exists(file))
        {
            return file;
        }

        if (!_codePictures.TryGetValue(id, out string? relative))
        {
            return null;
        }

        string picture = Path.GetFullPath(Path.Combine(ModFolder, relative));
        string root = Path.GetDirectoryName(Path.GetFullPath(ModFolder)) + Path.DirectorySeparatorChar;
        return picture.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(picture) ? picture : null;
    }

    private void AddImages(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(folder))
        {
            _storeImages!.TryAdd(Path.GetFileNameWithoutExtension(file), file);
        }
    }

    public List<ExportedArt> ReadExports()
    {
        List<ExportedArt> exports = new List<ExportedArt>();
        if (!Directory.Exists(ExportsFolder))
        {
            return exports;
        }

        List<string> notes = new List<string>(Directory.GetFiles(ExportsFolder, "*.txt"));
        if (Directory.Exists(StudioFolder))
        {
            notes.AddRange(Directory.GetFiles(StudioFolder, "*.txt"));
        }

        foreach (string info in notes)
        {
            string image = Path.ChangeExtension(info, ".png");
            if (!File.Exists(image))
            {
                continue;
            }

            ExportedArt art = new ExportedArt();
            art.File = image;
            art.Time = File.GetLastWriteTime(image);
            foreach (string line in File.ReadLines(info))
            {
                if (line.StartsWith("item: ", StringComparison.Ordinal))
                {
                    art.ItemName = line.Substring(6);
                }
                else if (line.StartsWith("templateId: ", StringComparison.Ordinal))
                {
                    art.ItemId = line.Substring(12).Trim();
                }
                else if (line.StartsWith("shape: ", StringComparison.Ordinal))
                {
                    art.Shape = line.Substring(7).Trim().Split(' ')[0];
                }
            }

            if (art.ItemName.Length == 0)
            {
                art.ItemName = Path.GetFileNameWithoutExtension(info);
            }
            exports.Add(art);
        }

        exports.Sort(
            delegate(ExportedArt a, ExportedArt b)
            {
                return b.Time.CompareTo(a.Time);
            }
        );
        return exports;
    }

    public List<SavedBuild> ReadBuilds()
    {
        List<SavedBuild> builds = new List<SavedBuild>();
        string profiles = Path.Combine(ServerFolder, "user", "profiles");
        if (!Directory.Exists(profiles))
        {
            return builds;
        }

        foreach (string file in Directory.GetFiles(profiles, "*.json"))
        {
            try
            {
                JsonNode? root = JsonNode.Parse(File.ReadAllText(file));
                string profile = root?["info"]?["username"]?.GetValue<string>() ?? Path.GetFileNameWithoutExtension(file);
                ReadBuildList(root?["userbuilds"]?["weaponBuilds"] as JsonArray, profile, false, builds);
                ReadBuildList(root?["userbuilds"]?["equipmentBuilds"] as JsonArray, profile, true, builds);
            }
            catch (Exception)
            {
                continue;
            }
        }

        return builds;
    }

    private static void ReadBuildList(JsonArray? list, string profile, bool isEquipment, List<SavedBuild> into)
    {
        if (list == null)
        {
            return;
        }

        foreach (JsonNode? node in list)
        {
            if (node?["Items"] is not JsonArray items || items.Count == 0)
            {
                continue;
            }

            SavedBuild build = new SavedBuild();
            build.Name = node["Name"]?.GetValue<string>() ?? "Unnamed";
            build.Profile = profile;
            build.Id = node["Id"]?.ToString() ?? "";
            build.Root = node["Root"]?.ToString() ?? "";
            build.IsEquipment = isEquipment;
            build.Items = (JsonArray)items.DeepClone();
            into.Add(build);
        }
    }
}
