using System.IO;
using System.Text;

namespace ExpansionStore.App.Data;

public class ModFile(string mod)
{
    public string Mod { get; } = mod;

    public Dictionary<string, int> Ranks { get; } = new Dictionary<string, int>();
}

public static class ModScanner
{
    private const int IdLength = 24;
    private const int DefinitionLength = 700;
    private const long BiggestFile = 40_000_000;
    private const string StoreMod = "ExpansionStore";

    private const int ListRank = 3;
    private const int ListedMods = 5;

    private static readonly HashSet<string> CacheFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "cache",
        "caches",
        "log",
        "logs",
        "temp",
    };

    private static readonly string[] DefinitionMarks = { "clone", "\"_props\"", "\"_parent\"", "overrideproperties" };

    public static HashSet<string> VanillaPresets(SptInstall install)
    {
        string file = Path.Combine(install.ServerFolder, "SPT_Data", "database", "globals.json");
        return File.Exists(file) ? FindIds(File.ReadAllBytes(file)) : new HashSet<string>();
    }

    public static Dictionary<string, List<string>> FindOwners(SptInstall install, HashSet<string> wanted)
    {
        string mods = Path.Combine(install.ServerFolder, "user", "mods");
        if (!Directory.Exists(mods))
        {
            return new Dictionary<string, List<string>>();
        }

        List<ModFile> files = new List<ModFile>();
        foreach (string folder in Directory.GetDirectories(mods))
        {
            ReadMod(new DirectoryInfo(folder), Path.GetFileName(folder), wanted, files);
        }

        return PickOwners(files);
    }

    private static void ReadMod(DirectoryInfo folder, string mod, HashSet<string> wanted, List<ModFile> files)
    {
        EnumerationOptions options = new EnumerationOptions();
        options.RecurseSubdirectories = true;
        options.IgnoreInaccessible = true;
        foreach (FileInfo file in folder.EnumerateFiles("*", options))
        {
            string extension = file.Extension.ToLowerInvariant();
            bool isDll = extension == ".dll";
            bool isJson = extension == ".json" || extension == ".jsonc" || extension == ".json5";
            if ((!isDll && !isJson) || (isJson && mod == StoreMod) || file.Length > BiggestFile)
            {
                continue;
            }

            if (IsInCache(Path.GetRelativePath(folder.FullName, file.FullName)))
            {
                continue;
            }

            try
            {
                ModFile read = ReadFile(file.FullName, mod, isDll, wanted);
                if (read.Ranks.Count > 0)
                {
                    files.Add(read);
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                continue;
            }
        }
    }

    private static bool IsInCache(string path)
    {
        string[] parts = path.Split(Path.DirectorySeparatorChar);
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (CacheFolders.Contains(parts[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static ModFile ReadFile(string file, string mod, bool isDll, HashSet<string> wanted)
    {
        byte[] data = File.ReadAllBytes(file);
        if (isDll)
        {
            data = WithoutZeros(data);
        }

        HashSet<string> found = FindIds(data);
        found.IntersectWith(wanted);
        ModFile result = new ModFile(mod);
        if (found.Count == 0)
        {
            return result;
        }

        string text = isDll ? "" : Encoding.Latin1.GetString(data);
        foreach (string id in found)
        {
            result.Ranks[id] = isDll ? 2 : RankIn(text, id);
        }

        return result;
    }

    private static Dictionary<string, List<string>> PickOwners(List<ModFile> files)
    {
        Dictionary<string, HashSet<string>> modsWithId = new Dictionary<string, HashSet<string>>();
        foreach (ModFile file in files)
        {
            foreach (string id in file.Ranks.Keys)
            {
                if (!modsWithId.TryGetValue(id, out HashSet<string>? mods))
                {
                    mods = new HashSet<string>();
                    modsWithId[id] = mods;
                }
                mods.Add(file.Mod);
            }
        }

        Dictionary<string, List<string>> owners = new Dictionary<string, List<string>>();
        Dictionary<string, int> ranks = new Dictionary<string, int>();
        foreach (ModFile file in files)
        {
            bool isList = ListsOtherMods(file, modsWithId);
            foreach (KeyValuePair<string, int> entry in file.Ranks)
            {
                string id = entry.Key;
                int rank = isList && entry.Value > 0 ? ListRank : entry.Value;
                bool known = ranks.TryGetValue(id, out int best);
                if (!known || rank < best)
                {
                    ranks[id] = rank;
                    owners[id] = new List<string> { file.Mod };
                }
                else if (rank == best && !owners[id].Contains(file.Mod))
                {
                    owners[id].Add(file.Mod);
                }
            }
        }

        foreach (string id in new List<string>(owners.Keys))
        {
            if (owners[id].Contains(StoreMod))
            {
                owners[id] = new List<string> { StoreMod };
            }
        }

        return owners;
    }

    private static bool ListsOtherMods(ModFile file, Dictionary<string, HashSet<string>> modsWithId)
    {
        HashSet<string> others = new HashSet<string>();
        foreach (string id in file.Ranks.Keys)
        {
            others.UnionWith(modsWithId[id]);
        }

        others.Remove(file.Mod);
        return others.Count >= ListedMods;
    }

    private static int RankIn(string text, string id)
    {
        int best = 2;
        string key = "\"" + id + "\"";
        int at = text.IndexOf(key, StringComparison.Ordinal);
        while (at >= 0)
        {
            int next = SkipSpaces(text, at + key.Length);
            if (next < text.Length && text[next] == ':')
            {
                next = SkipSpaces(text, next + 1);
                if (next < text.Length && text[next] == '{')
                {
                    best = 1;
                    string start = text.Substring(next, Math.Min(DefinitionLength, text.Length - next));
                    foreach (string mark in DefinitionMarks)
                    {
                        if (start.Contains(mark, StringComparison.OrdinalIgnoreCase))
                        {
                            return 0;
                        }
                    }
                }
            }
            at = text.IndexOf(key, at + key.Length, StringComparison.Ordinal);
        }

        return best;
    }

    private static int SkipSpaces(string text, int at)
    {
        while (at < text.Length && char.IsWhiteSpace(text[at]))
        {
            at++;
        }

        return at;
    }

    private static byte[] WithoutZeros(byte[] data)
    {
        byte[] kept = new byte[data.Length];
        int count = 0;
        foreach (byte value in data)
        {
            if (value != 0)
            {
                kept[count] = value;
                count++;
            }
        }

        Array.Resize(ref kept, count);
        return kept;
    }

    private static HashSet<string> FindIds(byte[] data)
    {
        HashSet<string> ids = new HashSet<string>();
        int length = 0;
        for (int i = 0; i < data.Length; i++)
        {
            byte value = data[i];
            bool isHex = (value >= '0' && value <= '9') || (value >= 'a' && value <= 'f');
            length = isHex ? length + 1 : 0;
            if (length >= IdLength)
            {
                ids.Add(Encoding.ASCII.GetString(data, i - IdLength + 1, IdLength));
            }
        }

        return ids;
    }
}
