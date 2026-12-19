using System.Text.Json.Serialization;

namespace ExpansionStore.Api;

public static class FieldType
{
    public const string Text = "text";
    public const string Number = "number";
    public const string Toggle = "toggle";
    public const string Choice = "choice";
    public const string Item = "item";
    public const string Trader = "trader";
    public const string Quest = "quest";
}

public class StoreField
{
    public StoreField(string id, string name, string type)
    {
        Id = id;
        Name = name;
        Type = type;
    }

    [JsonPropertyName("id")]
    public string Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; }

    [JsonPropertyName("help")]
    public string Help { get; set; } = "";

    [JsonPropertyName("default")]
    public string Default { get; set; } = "";

    [JsonPropertyName("options")]
    public List<string> Options { get; set; } = new List<string>();
}
