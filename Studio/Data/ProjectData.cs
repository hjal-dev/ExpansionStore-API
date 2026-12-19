using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class ProjectData
{
    public string ToText()
    {
        JsonObject all = new JsonObject();
        all["info"] = Info.DeepClone();
        all["content"] = Content.DeepClone();
        all["grants"] = Grants.DeepClone();
        return all.ToJsonString();
    }

    public static ProjectData FromText(string text)
    {
        JsonObject all = (JsonObject)JsonNode.Parse(text)!;
        ProjectData data = new ProjectData();
        data.Info = (JsonObject)all["info"]!.DeepClone();
        data.Content = (JsonObject)all["content"]!.DeepClone();
        data.Grants = (JsonObject)all["grants"]!.DeepClone();
        return data;
    }

    public JsonObject Info { get; set; } = new JsonObject();
    public JsonObject Content { get; set; } = new JsonObject();
    public JsonObject Grants { get; set; } = new JsonObject();
}
