using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class Draft
{
    public string? Folder { get; set; }
    public DateTime SavedAt { get; set; }
    public string Project { get; set; } = "";
    public Dictionary<string, string> Originals { get; set; } = new Dictionary<string, string>();
    public List<string> WholeIds { get; set; } = new List<string>();
    public Dictionary<string, PictureAdjust> Adjusts { get; set; } = new Dictionary<string, PictureAdjust>();

    private static string DraftFolder
    {
        get { return Path.Combine(AppSettings.Folder, "draft"); }
    }

    private static string DraftPath
    {
        get { return Path.Combine(DraftFolder, "draft.json"); }
    }

    public string Name
    {
        get { return ItemTrees.Text(JsonNode.Parse(Project)?["info"], "name"); }
    }

    public static Dictionary<string, string> OriginalsOf(TabProject project)
    {
        Dictionary<string, string> originals = new Dictionary<string, string>();
        foreach (ImageRef image in ProjectFiles.AllImages(project))
        {
            if (image.Source != null)
            {
                originals[image.Id] = image.Source;
            }
        }

        return originals;
    }

    public static void Write(TabProject project, string text)
    {
        string images = Path.Combine(DraftFolder, "images");
        Directory.CreateDirectory(images);
        foreach (ImageRef image in ProjectFiles.AllImages(project))
        {
            if (!image.Pending || image.File == null || !File.Exists(image.File))
            {
                continue;
            }

            string target = Path.Combine(images, Path.GetFileName(image.File));
            if (!File.Exists(target))
            {
                File.Copy(image.File, target);
            }
        }

        Draft draft = new Draft();
        draft.Folder = project.Folder;
        draft.SavedAt = DateTime.Now;
        draft.Project = text;
        draft.Originals = OriginalsOf(project);
        draft.WholeIds = new List<string>(ImageRef.WholeIds);
        draft.Adjusts = new Dictionary<string, PictureAdjust>(ImageRef.Adjusts);
        File.WriteAllText(DraftPath + ".tmp", JsonSerializer.Serialize(draft));
        File.Move(DraftPath + ".tmp", DraftPath, true);
    }

    public static Draft? Find()
    {
        try
        {
            Draft? draft = File.Exists(DraftPath) ? JsonSerializer.Deserialize<Draft>(File.ReadAllText(DraftPath)) : null;
            if (draft == null || draft.Name.Length == 0)
            {
                return null;
            }

            foreach (string id in draft.WholeIds)
            {
                ImageRef.WholeIds.Add(id);
            }
            foreach (KeyValuePair<string, PictureAdjust> adjust in draft.Adjusts)
            {
                ImageRef.Adjusts[adjust.Key] = adjust.Value;
            }
            return draft;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public TabProject Restore(SptInstall? install)
    {
        string images = Path.Combine(DraftFolder, "images");
        Directory.CreateDirectory(ImageTool.WorkFolder);
        if (Directory.Exists(images))
        {
            foreach (string file in Directory.GetFiles(images))
            {
                File.Copy(file, Path.Combine(ImageTool.WorkFolder, Path.GetFileName(file)), true);
            }
        }

        return ProjectFiles.FromData(ProjectData.FromText(Project), Folder, install, Originals);
    }

    public static void Delete()
    {
        if (Directory.Exists(DraftFolder))
        {
            Directory.Delete(DraftFolder, true);
        }
    }
}
