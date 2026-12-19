using System.IO;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class StorePage
{
    private StorePage(JsonObject content)
    {
        Content = content;
    }

    public JsonObject Content { get; }

    public static StorePage? Load(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        return JsonNode.Parse(File.ReadAllText(path)) is JsonObject content ? new StorePage(content) : null;
    }
}

public class PreviewBlock
{
    public JsonObject Raw { get; set; } = new JsonObject();
    public string Key { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Columns { get; set; } = 1;
    public int Rows { get; set; } = 1;
}
