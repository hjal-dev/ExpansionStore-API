using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ExpansionStore.App.Data;

public class StudioState
{
    [JsonPropertyName("problem")]
    public string Problem { get; set; } = "";

    [JsonPropertyName("request")]
    public string Request { get; set; } = "";

    [JsonPropertyName("working")]
    public bool Working { get; set; }

    [JsonPropertyName("done")]
    public int Done { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("port")]
    public int Port { get; set; }

    [JsonPropertyName("token")]
    public string Token { get; set; } = "";

    [JsonPropertyName("failed")]
    public Dictionary<string, string> Failed { get; set; } = new Dictionary<string, string>();
}

public class StudioLink
{
    private const double AliveSeconds = 6;

    private readonly string _folder;
    private readonly Snapshot _snapshot;
    private readonly List<string> _asked = new List<string>();
    private DateTime _askedAt;
    private string _request = "";
    private string _ending = "";

    public StudioLink(string folder, Snapshot snapshot)
    {
        _folder = folder;
        _snapshot = snapshot;
    }

    public string Folder
    {
        get { return _folder; }
    }

    public bool Waiting
    {
        get { return _request.Length > 0; }
    }

    private string RequestFile
    {
        get { return Path.Combine(_folder, "request.json"); }
    }

    public static bool IsDressed(LibraryEntry entry)
    {
        return entry.Type == ItemLibrary.MyKits || entry.Look == "suite" || entry.Look == "head";
    }

    public static bool CanPose(LibraryEntry entry)
    {
        return entry.Type == ItemLibrary.Items
            || entry.Type == ItemLibrary.Presets
            || entry.Type == ItemLibrary.MyBuilds
            || IsDressed(entry);
    }

    public static bool CanDraw(LibraryEntry entry)
    {
        bool flat = entry.Look == "wall" || entry.Look == "floor" || entry.Look == "ceiling" || entry.Look == "shootingRangeMark";
        return flat || CanPose(entry);
    }

    public JsonObject Describe(LibraryEntry entry, string show)
    {
        JsonObject item = new JsonObject();
        item["id"] = entry.Id;
        item["name"] = entry.Name;
        item["kind"] = KindOf(entry);
        item["show"] = show;
        JsonArray? parts = entry.Type == ItemLibrary.Presets ? _snapshot.FindPreset(entry.Id)?.Items : entry.Parts;
        if (parts != null)
        {
            item["parts"] = parts.DeepClone();
        }
        return item;
    }

    private static string KindOf(LibraryEntry entry)
    {
        if (entry.Type == ItemLibrary.MyKits)
        {
            return "kit";
        }
        if (IsDressed(entry))
        {
            return entry.Look;
        }

        return entry.Type == ItemLibrary.Hideout ? "hideout" : "item";
    }

    public void Ping()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "ping"), "");
    }

    public void Close()
    {
        if (!Directory.Exists(_folder))
        {
            return;
        }

        File.Delete(Path.Combine(_folder, "ping"));
        if (Waiting)
        {
            Cancel();
        }
    }

    public StudioState? ReadState()
    {
        string file = Path.Combine(_folder, "state.json");
        if (!File.Exists(file) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(file)).TotalSeconds > AliveSeconds)
        {
            return null;
        }

        return JsonSerializer.Deserialize<StudioState>(File.ReadAllText(file));
    }

    public void Ask(List<LibraryEntry> entries, int width, int height, double scale, Func<LibraryEntry, string> show)
    {
        _ending = width > 0 ? "-" + width + "x" + height : "";
        JsonArray items = new JsonArray();
        _asked.Clear();
        foreach (LibraryEntry entry in entries)
        {
            items.Add(Describe(entry, show(entry)));
            _asked.Add(entry.Id);
        }

        _request = Guid.NewGuid().ToString("N");
        _askedAt = DateTime.UtcNow;
        JsonObject request = new JsonObject();
        request["id"] = _request;
        request["width"] = width;
        request["height"] = height;
        request["lighting"] = JsonSerializer.SerializeToNode(CardLighting.Current);
        request["scale"] = scale;
        request["items"] = items;
        Directory.CreateDirectory(_folder);
        string draft = RequestFile + ".new";
        File.WriteAllText(draft, request.ToJsonString());
        File.Move(draft, RequestFile, true);
    }

    public void Cancel()
    {
        _request = "";
        File.Delete(RequestFile);
    }

    public bool IsFinished(StudioState state)
    {
        return Waiting && state.Request == _request && !state.Working && state.Done >= state.Total;
    }

    public bool IsMine(StudioState state)
    {
        return Waiting && state.Request == _request;
    }

    public void Finish()
    {
        _request = "";
    }

    public Dictionary<string, string> TakeNewPictures()
    {
        Dictionary<string, string> pictures = new Dictionary<string, string>();
        foreach (string id in new List<string>(_asked))
        {
            string file = Path.Combine(_folder, id + _ending + ".png");
            string note = Path.Combine(_folder, id + _ending + ".txt");
            if (File.Exists(file) && File.Exists(note) && File.GetLastWriteTimeUtc(note) >= _askedAt)
            {
                pictures[id] = file;
                _asked.Remove(id);
            }
        }

        return pictures;
    }
}
