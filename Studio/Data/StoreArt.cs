using System.IO;
using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class StoreArt
{
    private readonly Dictionary<string, string> _files = new Dictionary<string, string>();

    public StoreArt(SptInstall install)
    {
        List<ExportedArt> exports = install.ReadExports();
        foreach (ExportedArt art in exports)
        {
            if (art.Shape == ExportedArt.ItemShape)
            {
                _files.TryAdd(art.ItemId, art.File);
            }
        }
        foreach (ExportedArt art in exports)
        {
            _files.TryAdd(art.ItemId, art.File);
        }

        JsonObject? store = StorePage.Load(install.StorePagePath)?.Content;
        if (store == null)
        {
            return;
        }

        Dictionary<string, string> cards = new Dictionary<string, string>();
        foreach (JsonNode? page in store["pages"] as JsonArray ?? new JsonArray())
        {
            foreach (JsonNode? block in page?["blocks"] as JsonArray ?? new JsonArray())
            {
                if (block?["images"] is JsonArray images && images.Count > 0)
                {
                    cards.TryAdd(ItemTrees.Text(block, "offerId"), images[0]!.ToString());
                }
            }
        }

        List<string> grantFiles = new List<string>();
        grantFiles.Add(Path.Combine(Path.GetDirectoryName(install.ExtensionsFolder)!, "grants.json"));
        foreach (
            string folder in Directory.Exists(install.ExtensionsFolder) ? Directory.GetDirectories(install.ExtensionsFolder) : new string[0]
        )
        {
            grantFiles.Add(Path.Combine(folder, "grants.json"));
        }
        foreach (string file in grantFiles)
        {
            ReadGrants(file, cards, install);
        }
    }

    public void Set(string id, string file)
    {
        _files[id] = file;
    }

    public string? Find(string id)
    {
        return _files.TryGetValue(id, out string? file) ? file : null;
    }

    private void ReadGrants(string file, Dictionary<string, string> cards, SptInstall install)
    {
        if (!File.Exists(file) || JsonNode.Parse(File.ReadAllText(file))?["offers"] is not JsonObject offers)
        {
            return;
        }

        foreach (KeyValuePair<string, JsonNode?> pair in offers)
        {
            if (!cards.TryGetValue(pair.Key, out string? url) || pair.Value?["customizations"] is not JsonArray given || given.Count != 1)
            {
                continue;
            }

            string? picture = install.FindStoreImage(url);
            if (picture != null)
            {
                _files.TryAdd(ItemTrees.Text(given[0], "id"), picture);
            }
        }
    }
}
