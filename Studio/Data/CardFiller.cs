using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ExpansionStore.App.Data;

public static class CardFiller
{
    public static List<string> FindIds(string text)
    {
        List<string> ids = new List<string>();
        foreach (Match match in Regex.Matches(text, "(?<![0-9a-zA-Z])[0-9a-fA-F]{24}(?![0-9a-zA-Z])"))
        {
            ids.Add(match.Value.ToLowerInvariant());
        }

        return ids;
    }

    public static List<LibraryEntry> FindEntries(ItemLibrary library, List<string> ids, List<string> unknown)
    {
        Dictionary<string, LibraryEntry> byId = new Dictionary<string, LibraryEntry>();
        foreach (LibraryEntry entry in library.Entries)
        {
            byId.TryAdd(entry.Id, entry);
        }

        List<LibraryEntry> entries = new List<LibraryEntry>();
        foreach (string id in ids)
        {
            if (byId.TryGetValue(id, out LibraryEntry? entry))
            {
                entries.Add(entry);
            }
            else if (!unknown.Contains(id))
            {
                unknown.Add(id);
            }
        }

        return entries;
    }

    public static void Add(OfferModel offer, List<LibraryEntry> entries, Snapshot snapshot)
    {
        foreach (LibraryEntry entry in entries)
        {
            if (entry.Type == ItemLibrary.Items)
            {
                AddItem(offer, entry.Id, snapshot);
            }
            else if (entry.Type == ItemLibrary.Presets)
            {
                AddTree(offer, snapshot.FindPreset(entry.Id)?.Items);
            }
            else if (entry.Parts != null)
            {
                AddTree(offer, entry.Parts);
            }
            else if (!OfferTools.HasCustomization(offer, entry.Id))
            {
                offer.Customizations.Add(new CustomizationLine { Id = entry.Id, Type = entry.Look });
            }
        }

        if (offer.Customizations.Count > 0 && offer.Items.Count == 0 && offer.Trees.Count == 0)
        {
            offer.Countable = false;
        }
        bool unnamed = offer.Name == "New card" || offer.Name == "New offer" || offer.Name == "New group";
        if (unnamed && entries.Count > 0 && entries[0].Name.Length > 0)
        {
            offer.Name = entries[0].Name;
        }
    }

    private static void AddItem(OfferModel offer, string id, Snapshot snapshot)
    {
        PresetEntry? preset = snapshot.FindDefaultPreset(id);
        if (preset != null)
        {
            AddTree(offer, preset.Items);
            return;
        }

        foreach (ItemLine line in offer.Items)
        {
            if (line.Tpl == id)
            {
                line.Count++;
                return;
            }
        }
        offer.Items.Add(new ItemLine { Tpl = id, Count = 1 });
    }

    private static void AddTree(OfferModel offer, JsonArray? items)
    {
        if (items != null)
        {
            offer.Trees.Add(new TreeLine { Items = ItemTrees.WithFreshIds(items) });
        }
    }
}
