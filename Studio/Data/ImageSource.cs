using System.IO;

namespace ExpansionStore.App.Data;

public class ImageSource
{
    private readonly string? _folder;
    private readonly SptInstall? _install;
    private readonly TabProject _project;
    private readonly Dictionary<string, string> _originals;

    public ImageSource(string? folder, SptInstall? install, TabProject project, Dictionary<string, string> originals)
    {
        _folder = folder;
        _install = install;
        _project = project;
        _originals = originals;
    }

    public ImageRef? Read(string url)
    {
        if (url.Length == 0)
        {
            return null;
        }

        ImageRef image = new ImageRef();
        image.Url = url;
        string id = image.Id;
        if (_originals.TryGetValue(id, out string? original) && File.Exists(original))
        {
            image.Source = original;
        }

        string? saved = _folder == null ? null : FindFile(Path.Combine(_folder, "images"), id);
        if (saved != null)
        {
            image.File = saved;
            _project.LoadedImages.Add(id);
            return image;
        }

        string? waiting = FindFile(ImageTool.WorkFolder, id);
        if (waiting != null)
        {
            image.File = waiting;
            image.Pending = true;
            return image;
        }

        image.File = _install?.FindStoreImage(url);
        return image;
    }

    private static string? FindFile(string folder, string id)
    {
        if (id.Length == 0 || !Directory.Exists(folder))
        {
            return null;
        }

        string[] files = Directory.GetFiles(folder, id + ".*");
        return files.Length > 0 ? files[0] : null;
    }
}
