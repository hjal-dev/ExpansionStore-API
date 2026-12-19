using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static class PreviewItemGrids
{
    public static JsonObject Load(string extensions)
    {
        JsonObject grids = new JsonObject();
        try
        {
            if (Directory.Exists(extensions))
            {
                foreach (string folder in Directory.GetDirectories(extensions))
                {
                    Read(Path.Combine(folder, "grid.json"), grids);
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return grids;
    }

    private static void Read(string file, JsonObject grids)
    {
        try
        {
            if (!File.Exists(file) || JsonNode.Parse(File.ReadAllText(file)) is not JsonObject found)
            {
                return;
            }
            foreach (KeyValuePair<string, JsonNode?> entry in found)
            {
                if (entry.Value is JsonArray cells && cells.Count > 0)
                {
                    grids[entry.Key] = cells.DeepClone();
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
    }
}
