using System.IO;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class SavedProject
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Folder { get; set; } = "";
    public DateTime SavedAt { get; set; }
    public bool HasNewerWork { get; set; }
}

public static class Projects
{
    private static readonly string[] Files = new string[] { "content.json", "grants.json", "addon.json" };

    public static string Folder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Expansion Store API");

    public static List<SavedProject> FindSaved()
    {
        return FindIn(Folder);
    }

    public static List<SavedProject> FindInStore(SptInstall install)
    {
        List<SavedProject> found = FindIn(install.ExtensionsFolder);
        found.AddRange(FindIn(Path.Combine(install.ModFolder, "addons")));
        List<SavedProject> saved = FindSaved();
        foreach (SavedProject project in found)
        {
            foreach (SavedProject work in saved)
            {
                if (work.Id == project.Id && work.SavedAt > project.SavedAt && !IsInStore(work.Folder, project.Folder))
                {
                    project.HasNewerWork = true;
                }
            }
        }

        return found;
    }

    private static List<SavedProject> FindIn(string parent)
    {
        List<SavedProject> found = new List<SavedProject>();
        if (!Directory.Exists(parent))
        {
            return found;
        }

        foreach (string folder in Directory.GetDirectories(parent))
        {
            string info = Path.Combine(folder, "addon.json");
            string content = Path.Combine(folder, "content.json");
            if (!File.Exists(info) || !File.Exists(content))
            {
                continue;
            }

            SavedProject project = new SavedProject();
            project.Folder = folder;
            project.SavedAt = File.GetLastWriteTime(content);
            try
            {
                JsonNode? data = JsonNode.Parse(File.ReadAllText(info));
                project.Id = ItemTrees.Text(data, "id");
                project.Name = ItemTrees.Text(data, "name");
            }
            catch (Exception)
            {
                continue;
            }

            if (project.Name.Length == 0)
            {
                project.Name = Path.GetFileName(folder);
            }
            found.Add(project);
        }

        found.Sort(
            delegate(SavedProject one, SavedProject other)
            {
                return other.SavedAt.CompareTo(one.SavedAt);
            }
        );
        return found;
    }

    public static string WorkFolderFor(TabProject project, SptInstall install)
    {
        if (project.Folder != null && !IsInside(project.Folder, install.ServerFolder))
        {
            return project.Folder;
        }

        return Path.Combine(Folder, project.Id);
    }

    public static string StoreFolderFor(string id, SptInstall install)
    {
        foreach (SavedProject project in FindInStore(install))
        {
            if (project.Id == id)
            {
                return project.Folder;
            }
        }

        return Path.Combine(install.ExtensionsFolder, id);
    }

    public static void KeepOlderWork(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Move(folder, folder + "-older-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        }
    }

    public static void CopyToStore(string work, string store)
    {
        string images = Path.Combine(store, "images");
        Directory.CreateDirectory(images);
        string workImages = Path.Combine(work, "images");
        if (Directory.Exists(workImages))
        {
            foreach (string file in Directory.GetFiles(workImages))
            {
                File.Copy(file, Path.Combine(images, Path.GetFileName(file)), true);
            }
        }

        foreach (string file in Files)
        {
            File.Copy(Path.Combine(work, file), Path.Combine(store, file), true);
        }

        foreach (string file in Directory.GetFiles(images))
        {
            if (!File.Exists(Path.Combine(workImages, Path.GetFileName(file))))
            {
                Directory.CreateDirectory(ImageTool.WorkFolder);
                File.Move(file, Path.Combine(ImageTool.WorkFolder, Path.GetFileName(file)), true);
            }
        }
    }

    public static bool IsInStore(string? work, string store)
    {
        if (work == null)
        {
            return false;
        }

        foreach (string file in Files)
        {
            string one = Path.Combine(work, file);
            string other = Path.Combine(store, file);
            if (!File.Exists(one) || !File.Exists(other) || File.ReadAllText(one) != File.ReadAllText(other))
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsInside(string folder, string parent)
    {
        string full = Path.GetFullPath(folder).TrimEnd('\\', '/') + "\\";
        string root = Path.GetFullPath(parent).TrimEnd('\\', '/') + "\\";
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }
}
