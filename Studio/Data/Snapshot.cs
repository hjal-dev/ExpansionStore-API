using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExpansionStore.App.Data;

public class Snapshot
{
    private const string BattlePassTabId = "6a63626830639f94292e2817";
    private const string KordBreachTabId = "6a6363d46f1ea57420567671";
    public const string TokensTabId = "7d1c5e0b9a2f4e6d8c3b1a90";
    public const int SupportedSchema = 1;

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; }

    [JsonPropertyName("storeVersion")]
    public string StoreVersion { get; set; } = "1.0.0";

    [JsonPropertyName("writtenAt")]
    public string WrittenAt { get; set; } = "";

    [JsonPropertyName("categories")]
    public List<CategoryEntry> Categories { get; set; } = new List<CategoryEntry>();

    [JsonPropertyName("tabAliases")]
    public Dictionary<string, string> TabAliases { get; set; } = new Dictionary<string, string>();

    [JsonPropertyName("placementAliases")]
    public Dictionary<string, string> PlacementAliases { get; set; } =
        new Dictionary<string, string> { { BattlePassTabId, KordBreachTabId } };

    [JsonPropertyName("tokenPacks")]
    public Dictionary<string, SnapshotTokenPack>? TokenPacks { get; set; }

    [JsonPropertyName("items")]
    public List<ItemEntry> Items { get; set; } = new List<ItemEntry>();

    [JsonPropertyName("presets")]
    public List<PresetEntry> Presets { get; set; } = new List<PresetEntry>();

    [JsonPropertyName("customizations")]
    public List<CustomizationEntry> Customizations { get; set; } = new List<CustomizationEntry>();

    [JsonPropertyName("gifts")]
    public List<NamedEntry> Gifts { get; set; } = new List<NamedEntry>();

    [JsonPropertyName("traders")]
    public List<NamedEntry> Traders { get; set; } = new List<NamedEntry>();

    [JsonPropertyName("traderOffers")]
    public List<TraderOfferEntry> TraderOffers { get; set; } = new List<TraderOfferEntry>();

    [JsonPropertyName("quests")]
    public List<NamedEntry> Quests { get; set; } = new List<NamedEntry>();

    [JsonPropertyName("hideoutAreas")]
    public List<AreaEntry> HideoutAreas { get; set; } = new List<AreaEntry>();

    [JsonPropertyName("upgradeKits")]
    public List<KitEntry> UpgradeKits { get; set; } = new List<KitEntry>();

    [JsonPropertyName("craftKits")]
    public List<KitEntry> CraftKits { get; set; } = new List<KitEntry>();

    [JsonPropertyName("tokens")]
    public List<NamedEntry> Tokens { get; set; } = new List<NamedEntry>();

    [JsonPropertyName("tabs")]
    public List<TabEntry> Tabs { get; set; } = new List<TabEntry>();

    [JsonPropertyName("offers")]
    public List<OfferEntry> Offers { get; set; } = new List<OfferEntry>();

    [JsonPropertyName("addons")]
    public List<AddonEntry> Addons { get; set; } = new List<AddonEntry>();

    [JsonPropertyName("rewardKinds")]
    public List<KindEntry> RewardKinds { get; set; } = new List<KindEntry>();

    [JsonPropertyName("requirementKinds")]
    public List<KindEntry> RequirementKinds { get; set; } = new List<KindEntry>();

    [JsonPropertyName("pictures")]
    public Dictionary<string, string> Pictures { get; set; } = new Dictionary<string, string>();

    public TabEntry? FindTab(string id)
    {
        foreach (TabEntry tab in Tabs)
        {
            if (tab.Id == id)
            {
                return tab;
            }
        }

        return null;
    }

    [JsonIgnore]
    public Dictionary<string, List<string>>? Owners { get; set; }

    [JsonIgnore]
    public HashSet<string> ModPresets { get; set; } = new HashSet<string>();

    private readonly Dictionary<string, ItemEntry> _itemsById = new Dictionary<string, ItemEntry>();
    private readonly Dictionary<string, CategoryEntry> _categoriesById = new Dictionary<string, CategoryEntry>();
    private readonly Dictionary<string, PresetEntry> _presetsById = new Dictionary<string, PresetEntry>();
    private readonly Dictionary<string, PresetEntry> _defaultPresets = new Dictionary<string, PresetEntry>();
    private readonly Dictionary<string, CustomizationEntry> _customizationsById = new Dictionary<string, CustomizationEntry>();

    public string PlacementPage(string tabId)
    {
        return PlacementAliases.TryGetValue(tabId, out string? target) ? target : tabId;
    }

    public static Snapshot Load(string path)
    {
        Snapshot snapshot = JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(path)) ?? new Snapshot();
        if (snapshot.SchemaVersion > SupportedSchema)
        {
            throw new InvalidDataException("This snapshot comes from a newer Expansion Store. Update the app.");
        }

        snapshot.BuildIndexes();
        return snapshot;
    }

    public void BuildIndexes()
    {
        foreach (CategoryEntry category in Categories)
        {
            _categoriesById[category.Id] = category;
        }

        foreach (ItemEntry item in Items)
        {
            _itemsById[item.Id] = item;
            item.CategoryName = _categoriesById.TryGetValue(item.CategoryId, out CategoryEntry? category) ? category.Name : "";
        }

        foreach (PresetEntry preset in Presets)
        {
            _presetsById[preset.Id] = preset;
            if (preset.IsDefault || !_defaultPresets.ContainsKey(preset.Tpl))
            {
                _defaultPresets[preset.Tpl] = preset;
            }
        }

        foreach (CustomizationEntry customization in Customizations)
        {
            _customizationsById[customization.Id] = customization;
        }
    }

    public ItemEntry? FindItem(string id)
    {
        return _itemsById.TryGetValue(id, out ItemEntry? item) ? item : null;
    }

    public PresetEntry? FindPreset(string id)
    {
        return _presetsById.TryGetValue(id, out PresetEntry? preset) ? preset : null;
    }

    public PresetEntry? FindDefaultPreset(string tpl)
    {
        return _defaultPresets.TryGetValue(tpl, out PresetEntry? preset) ? preset : null;
    }

    public CustomizationEntry? FindCustomization(string id)
    {
        return _customizationsById.TryGetValue(id, out CustomizationEntry? customization) ? customization : null;
    }

    public string ItemName(string id)
    {
        ItemEntry? item = FindItem(id);
        return item != null ? item.Name : "Unknown item " + id;
    }

    public static string NameOf(IEnumerable<NamedEntry> entries, string id)
    {
        foreach (NamedEntry entry in entries)
        {
            if (entry.Id == id)
            {
                return entry.Name;
            }
        }

        return id;
    }

    public HashSet<string> CategoryWithChildren(string categoryId)
    {
        HashSet<string> found = new HashSet<string>();
        Queue<string> waiting = new Queue<string>();
        waiting.Enqueue(categoryId);
        while (waiting.Count > 0)
        {
            string current = waiting.Dequeue();
            if (!found.Add(current))
            {
                continue;
            }

            foreach (CategoryEntry category in Categories)
            {
                if (category.ParentId == current)
                {
                    waiting.Enqueue(category.Id);
                }
            }
        }

        return found;
    }

    public bool TakesSubTabs(TabEntry tab, string projectId)
    {
        if (tab.ParentId != null || tab.AddonId != null || tab.IsHiddenFor(projectId))
        {
            return false;
        }
        if (tab.OpenForCards)
        {
            return true;
        }

        foreach (TabEntry child in Tabs)
        {
            if (child.ParentId == tab.Id && child.OpenForCards)
            {
                return true;
            }
        }

        return false;
    }
}
