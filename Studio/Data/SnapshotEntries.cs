using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ExpansionStore.App.Data;

public record SnapshotTokenPack(
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("count")] int Count,
    [property: JsonPropertyName("icon")] string Icon
);

public class NamedEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

public class CategoryEntry : NamedEntry
{
    [JsonPropertyName("parentId")]
    public string? ParentId { get; set; }
}

public class ItemEntry : NamedEntry
{
    [JsonPropertyName("shortName")]
    public string ShortName { get; set; } = "";

    [JsonPropertyName("categoryId")]
    public string CategoryId { get; set; } = "";

    [JsonPropertyName("maxStack")]
    public int MaxStack { get; set; } = 1;

    [JsonPropertyName("price")]
    public double Price { get; set; }

    [JsonPropertyName("modded")]
    public bool Modded { get; set; }

    [JsonPropertyName("questItem")]
    public bool QuestItem { get; set; }

    [JsonIgnore]
    public string CategoryName { get; set; } = "";

    [JsonIgnore]
    public string Origin
    {
        get { return Modded ? "Mod" : "Tarkov"; }
    }
}

public class PresetEntry : NamedEntry
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("items")]
    public JsonArray Items { get; set; } = new JsonArray();
}

public class CustomizationEntry : NamedEntry
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("group")]
    public string Group { get; set; } = "";

    [JsonPropertyName("side")]
    public string Side { get; set; } = "";

    [JsonPropertyName("modded")]
    public bool Modded { get; set; }
}

public class KitItemEntry
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("count")]
    public int Count { get; set; } = 1;
}

public class KitEntry : NamedEntry
{
    [JsonPropertyName("area")]
    public int Area { get; set; }

    [JsonPropertyName("areaName")]
    public string AreaName { get; set; } = "";

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("items")]
    public List<KitItemEntry> Items { get; set; } = new List<KitItemEntry>();
}

public class AreaEntry
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("maxLevel")]
    public int MaxLevel { get; set; }
}

public class TabEntry : NamedEntry
{
    [JsonPropertyName("parentId")]
    public string? ParentId { get; set; }

    [JsonPropertyName("order")]
    public int Order { get; set; }

    [JsonPropertyName("iconUrl")]
    public string IconUrl { get; set; } = "";

    [JsonPropertyName("openForCards")]
    public bool OpenForCards { get; set; }

    [JsonPropertyName("hiddenUntilFilled")]
    public bool HiddenUntilFilled { get; set; }

    [JsonPropertyName("filledBy")]
    public List<string> FilledBy { get; set; } = new List<string>();

    public bool IsHiddenFor(string projectId)
    {
        if (!HiddenUntilFilled)
        {
            return false;
        }

        foreach (string addonId in FilledBy)
        {
            if (addonId != projectId)
            {
                return false;
            }
        }

        return true;
    }

    [JsonPropertyName("selectedIconUrl")]
    public string SelectedIconUrl { get; set; } = "";

    [JsonPropertyName("addonId")]
    public string? AddonId { get; set; }
}

public class OfferEntry : NamedEntry
{
    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("purchasable")]
    public bool Purchasable { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("addonId")]
    public string? AddonId { get; set; }
}

public class AddonEntry : NamedEntry
{
    [JsonPropertyName("fromCode")]
    public bool FromCode { get; set; }

    [JsonPropertyName("author")]
    public string Author { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("folder")]
    public string Folder { get; set; } = "";

    [JsonPropertyName("disabled")]
    public bool Disabled { get; set; }

    [JsonPropertyName("problem")]
    public string? Problem { get; set; }
}

public class FieldEntry : NamedEntry
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("help")]
    public string Help { get; set; } = "";

    [JsonPropertyName("default")]
    public string Default { get; set; } = "";

    [JsonPropertyName("options")]
    public List<string> Options { get; set; } = new List<string>();
}

public class KindEntry : NamedEntry
{
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("fields")]
    public List<FieldEntry> Fields { get; set; } = new List<FieldEntry>();
}

public class TraderOfferEntry
{
    [JsonPropertyName("trader")]
    public string Trader { get; set; } = "";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("price")]
    public string Price { get; set; } = "";
}
