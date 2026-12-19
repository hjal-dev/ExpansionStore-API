using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class LibraryEntry
{
    public const string Tarkov = "Tarkov";
    public const string Searching = "...";
    public const string UnknownMod = "Unknown mod";
    public const string MultipleMods = "Multiple mods";
    public const string Yours = "Made by you";

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ShortName { get; set; } = "";
    public string Type { get; set; } = "";
    public string Category { get; set; } = "";
    public string ShortCategory
    {
        get
        {
            int mark = Category.LastIndexOf(ItemLibrary.PathMark, StringComparison.Ordinal);
            return mark < 0 ? Category : Category.Substring(mark + ItemLibrary.PathMark.Length);
        }
    }
    public string Mod { get; set; } = Tarkov;
    public string PictureId { get; set; } = "";
    public string Look { get; set; } = "";
    public JsonArray? Parts { get; set; }
    public List<string> PossibleMods { get; set; } = new List<string>();
    public double Price { get; set; }
    public bool Modded { get; set; }
    public bool Unused { get; set; }
}

public class Suggestion
{
    public string Kind { get; set; } = "";
    public string Text { get; set; } = "";
    public string Note { get; set; } = "";
    public LibraryEntry? Entry { get; set; }
}

public class ItemLibrary
{
    public const string Items = "Items";
    public const string Presets = "Weapon and gear presets";
    public const string Clothing = "Clothing and voices";
    public const string Hideout = "Hideout";
    public const string Other = "Other looks";
    public const string MyBuilds = "Your weapon builds";
    public const string MyKits = "Your kits";
    public const string PathMark = " > ";

    private const int MostFilterSuggestions = 2;

    public static readonly string[] Types = { Items, Presets, MyBuilds, MyKits, Clothing, Hideout, Other };

    public ItemLibrary(Snapshot snapshot, List<SavedBuild> builds)
    {
        AddBuilds(snapshot, builds);
        Dictionary<string, CategoryEntry> categories = new Dictionary<string, CategoryEntry>();
        foreach (CategoryEntry category in snapshot.Categories)
        {
            categories[category.Id] = category;
        }

        foreach (ItemEntry item in snapshot.Items)
        {
            LibraryEntry entry = new LibraryEntry();
            entry.Id = item.Id;
            entry.PictureId = item.Id;
            entry.Name = item.Name;
            entry.ShortName = item.ShortName;
            entry.Type = Items;
            entry.Category = PathOf(item.CategoryId, categories);
            entry.Price = item.Price;
            entry.Unused = item.QuestItem || item.Name.Contains("DO NOT USE") || item.Name.Contains("DO_NOT_USE");
            SetModded(entry, item.Modded);
            Entries.Add(entry);
        }

        foreach (PresetEntry preset in snapshot.Presets)
        {
            ItemEntry? item = snapshot.FindItem(preset.Tpl);
            LibraryEntry entry = new LibraryEntry();
            entry.Id = preset.Id;
            entry.PictureId = preset.Tpl;
            entry.Name = preset.Name;
            entry.ShortName = item?.ShortName ?? "";
            entry.Type = Presets;
            entry.Category = item == null ? "" : PathOf(item.CategoryId, categories);
            SetModded(entry, item?.Modded == true);
            Entries.Add(entry);
        }

        foreach (CustomizationEntry look in snapshot.Customizations)
        {
            LibraryEntry entry = new LibraryEntry();
            entry.Id = look.Id;
            entry.PictureId = look.Id;
            entry.Name = look.Name;
            entry.Type = TypeOf(look.Type);
            entry.Look = look.Type;
            entry.Category = look.Group;
            SetModded(entry, look.Modded);
            Entries.Add(entry);
        }
    }

    public List<LibraryEntry> Entries { get; } = new List<LibraryEntry>();

    private void AddBuilds(Snapshot snapshot, List<SavedBuild> builds)
    {
        foreach (SavedBuild build in builds)
        {
            JsonNode? root = FindRoot(build);
            if (build.Id.Length == 0 || root == null)
            {
                continue;
            }

            JsonArray parts = new JsonArray();
            parts.Add(root.DeepClone());
            foreach (JsonNode? part in build.Items)
            {
                if (part != null && part != root)
                {
                    parts.Add(part.DeepClone());
                }
            }

            LibraryEntry entry = new LibraryEntry();
            entry.Id = build.Id;
            entry.Name = build.Name;
            entry.Type = build.IsEquipment ? MyKits : MyBuilds;
            entry.Category = build.Profile;
            entry.Mod = LibraryEntry.Yours;
            entry.Parts = parts;
            entry.PictureId = build.IsEquipment ? build.Id : root["_tpl"]?.ToString() ?? "";
            entry.ShortName = build.IsEquipment ? "" : snapshot.FindItem(entry.PictureId)?.ShortName ?? "";
            Entries.Add(entry);
        }
    }

    private static JsonNode? FindRoot(SavedBuild build)
    {
        foreach (JsonNode? part in build.Items)
        {
            if (part?["_id"]?.ToString() == build.Root)
            {
                return part;
            }
        }

        return null;
    }

    public static string[] WordsOf(string text)
    {
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    public static Dictionary<string, List<string>> ReadOwners(SptInstall install, List<LibraryEntry> entries, HashSet<string> modPresets)
    {
        HashSet<string> vanillaPresets = ModScanner.VanillaPresets(install);
        HashSet<string> wanted = new HashSet<string>();
        foreach (LibraryEntry entry in entries)
        {
            bool presetFromMod = entry.Type == Presets && vanillaPresets.Count > 0 && !vanillaPresets.Contains(entry.Id);
            if (presetFromMod)
            {
                modPresets.Add(entry.Id);
            }
            if (entry.Modded || presetFromMod)
            {
                wanted.Add(entry.Id);
                if (entry.Modded)
                {
                    wanted.Add(entry.PictureId);
                }
            }
        }

        return ModScanner.FindOwners(install, wanted);
    }

    public void SetOwners(Dictionary<string, List<string>> owners, HashSet<string> modPresets)
    {
        foreach (LibraryEntry entry in Entries)
        {
            if (modPresets.Contains(entry.Id))
            {
                entry.Modded = true;
            }
            if (!entry.Modded)
            {
                continue;
            }

            if (!owners.TryGetValue(entry.Id, out List<string>? mods))
            {
                owners.TryGetValue(entry.PictureId, out mods);
            }
            entry.PossibleMods = mods ?? new List<string>();
            entry.Mod = entry.PossibleMods.Count switch
            {
                0 => LibraryEntry.UnknownMod,
                1 => entry.PossibleMods[0],
                _ => LibraryEntry.MultipleMods,
            };
        }
    }

    public HashSet<string> HiddenTypes { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> HiddenCategories { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> HiddenSources { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public List<LibraryEntry> Find(string text, string type, string category, string mod, bool unused)
    {
        string[] words = WordsOf(text);
        List<KeyValuePair<int, LibraryEntry>> found = new List<KeyValuePair<int, LibraryEntry>>();
        foreach (LibraryEntry entry in Entries)
        {
            bool wrongType = type.Length > 0 && entry.Type != type;
            bool wrongMod = mod.Length > 0 && entry.Mod != mod;
            bool hidden = Hidden(entry) || (!unused && entry.Unused);
            if (wrongType || wrongMod || hidden || !IsInside(entry.Category, category) || !HasWords(entry, words))
            {
                continue;
            }

            found.Add(new KeyValuePair<int, LibraryEntry>(RankOf(entry, text.Trim()), entry));
        }

        found.Sort(
            delegate(KeyValuePair<int, LibraryEntry> a, KeyValuePair<int, LibraryEntry> b)
            {
                int order = a.Key.CompareTo(b.Key);
                if (order == 0)
                {
                    order = string.Compare(a.Value.Name, b.Value.Name, StringComparison.OrdinalIgnoreCase);
                }
                return order != 0 ? order : string.CompareOrdinal(a.Value.Id, b.Value.Id);
            }
        );

        List<LibraryEntry> entries = new List<LibraryEntry>();
        foreach (KeyValuePair<int, LibraryEntry> pair in found)
        {
            entries.Add(pair.Value);
        }

        return entries;
    }

    public static List<Suggestion> Suggest(
        string text,
        List<LibraryEntry> found,
        SortedDictionary<string, int> mods,
        SortedDictionary<string, int> categories,
        int most
    )
    {
        List<Suggestion> suggestions = new List<Suggestion>();
        string[] words = WordsOf(text);
        if (words.Length == 0)
        {
            return suggestions;
        }

        AddFilters(suggestions, "Mod", mods, words);
        AddFilters(suggestions, "Category", categories, words);
        HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (LibraryEntry entry in found)
        {
            if (suggestions.Count >= most)
            {
                break;
            }
            if (names.Add(entry.Name))
            {
                Suggestion suggestion = new Suggestion();
                suggestion.Text = entry.Name;
                suggestion.Note = entry.Mod == LibraryEntry.Searching ? entry.Type : entry.Type + "  -  " + entry.Mod;
                suggestion.Entry = entry;
                suggestions.Add(suggestion);
            }
        }

        return suggestions;
    }

    public SortedDictionary<string, int> CountMods(string type, bool unused, bool includeHidden = false)
    {
        SortedDictionary<string, int> counts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (LibraryEntry entry in Entries)
        {
            bool rightType = type.Length == 0 || entry.Type == type;
            if (rightType && (unused || !entry.Unused) && entry.Mod != LibraryEntry.Searching && (includeHidden || !Hidden(entry)))
            {
                AddOne(counts, entry.Mod);
            }
        }

        return counts;
    }

    public SortedDictionary<string, int> CountCategories(string type, bool unused, bool includeHidden = false)
    {
        SortedDictionary<string, int> counts = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (LibraryEntry entry in Entries)
        {
            bool wrongType = type.Length > 0 && entry.Type != type;
            if (wrongType || (!unused && entry.Unused) || entry.Category.Length == 0 || (!includeHidden && Hidden(entry)))
            {
                continue;
            }

            int mark = entry.Category.IndexOf(PathMark, StringComparison.Ordinal);
            while (mark >= 0)
            {
                AddOne(counts, entry.Category.Substring(0, mark));
                mark = entry.Category.IndexOf(PathMark, mark + PathMark.Length, StringComparison.Ordinal);
            }
            AddOne(counts, entry.Category);
        }

        return counts;
    }

    private static void AddFilters(List<Suggestion> into, string kind, SortedDictionary<string, int> counts, string[] words)
    {
        int added = 0;
        foreach (KeyValuePair<string, int> count in counts)
        {
            if (added < MostFilterSuggestions && ContainsAll(count.Key, words))
            {
                Suggestion suggestion = new Suggestion();
                suggestion.Kind = kind;
                suggestion.Text = count.Key;
                suggestion.Note = kind + "  -  show all " + count.Value;
                into.Add(suggestion);
                added++;
            }
        }
    }

    private static void AddOne(SortedDictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out int count);
        counts[key] = count + 1;
    }

    private static void SetModded(LibraryEntry entry, bool modded)
    {
        entry.Modded = modded;
        entry.Mod = modded ? LibraryEntry.Searching : LibraryEntry.Tarkov;
    }

    public bool CategoryHidden(string category)
    {
        if (HiddenCategories.Count == 0)
        {
            return false;
        }
        if (HiddenCategories.Contains(category))
        {
            return true;
        }

        int mark = category.IndexOf(PathMark, StringComparison.Ordinal);
        while (mark >= 0)
        {
            if (HiddenCategories.Contains(category[..mark]))
            {
                return true;
            }
            mark = category.IndexOf(PathMark, mark + PathMark.Length, StringComparison.Ordinal);
        }
        return false;
    }

    private bool Hidden(LibraryEntry entry)
    {
        return HiddenTypes.Contains(entry.Type) || HiddenSources.Contains(entry.Mod) || CategoryHidden(entry.Category);
    }

    private static bool IsInside(string category, string wanted)
    {
        return wanted.Length == 0
            || category.Equals(wanted, StringComparison.OrdinalIgnoreCase)
            || category.StartsWith(wanted + PathMark, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasWords(LibraryEntry entry, string[] words)
    {
        foreach (string word in words)
        {
            bool inName = entry.Name.Contains(word, StringComparison.OrdinalIgnoreCase);
            bool inShortName = entry.ShortName.Contains(word, StringComparison.OrdinalIgnoreCase);
            if (!inName && !inShortName && !entry.Id.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ContainsAll(string text, string[] words)
    {
        foreach (string word in words)
        {
            if (!text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static int RankOf(LibraryEntry entry, string text)
    {
        if (text.Length == 0)
        {
            return 0;
        }
        if (entry.ShortName.Equals(text, StringComparison.OrdinalIgnoreCase) || entry.Name.Equals(text, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }
        if (entry.Name.StartsWith(text, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }
        if (entry.Name.Contains(" " + text, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return entry.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ? 3 : 4;
    }

    private static string PathOf(string id, Dictionary<string, CategoryEntry> categories)
    {
        string path = "";
        string? next = id;
        for (int depth = 0; depth < 10 && next != null && categories.TryGetValue(next, out CategoryEntry? category); depth++)
        {
            path = path.Length == 0 ? category.Name : category.Name + PathMark + path;
            next = category.ParentId;
        }

        return path;
    }

    private static string TypeOf(string type)
    {
        switch (type)
        {
            case "suite":
            case "head":
            case "voice":
                return Clothing;
            case "wall":
            case "floor":
            case "ceiling":
            case "light":
            case "shootingRangeMark":
            case "mannequinPose":
                return Hideout;
            default:
                return Other;
        }
    }
}
