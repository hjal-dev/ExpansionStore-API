using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExpansionStore.App.Data;

public class AddonOverrides
{
    [JsonPropertyName("disabledAddons")]
    public List<string> DisabledAddons { get; set; } = new List<string>();

    [JsonPropertyName("prices")]
    public Dictionary<string, int> Prices { get; set; } = new Dictionary<string, int>();

    public static AddonOverrides Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AddonOverrides();
        }

        AddonOverrides loaded = JsonSerializer.Deserialize<AddonOverrides>(File.ReadAllText(path)) ?? new AddonOverrides();
        loaded.DisabledAddons ??= new List<string>();
        loaded.Prices ??= new Dictionary<string, int>();
        return loaded;
    }

    public void Save(string path)
    {
        JsonSerializerOptions options = new JsonSerializerOptions();
        options.WriteIndented = true;
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, options));
        File.Move(temporary, path, true);
    }

    public bool IsDisabled(string addonId)
    {
        foreach (string disabled in DisabledAddons)
        {
            if (string.Equals(disabled, addonId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void SetDisabled(string addonId, bool disabled)
    {
        DisabledAddons.RemoveAll(
            delegate(string id)
            {
                return string.Equals(id, addonId, StringComparison.OrdinalIgnoreCase);
            }
        );
        if (disabled)
        {
            DisabledAddons.Add(addonId);
        }
    }
}
