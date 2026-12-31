using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public partial class PreviewBuilder
{
    private void AddPrice(JsonObject into, string offerId)
    {
        if (!_prices.TryGetValue(offerId, out JsonObject? price))
        {
            into["price"] = null;
            return;
        }

        int now = ProjectFiles.Number(price, "amountWithDiscount", 0);
        int before = ProjectFiles.Number(price, "amount", 0);
        into["price"] = now;
        if (before > now && before > 0)
        {
            into["oldPrice"] = before;
            into["percent"] = (int)Math.Round((before - now) * 100.0 / before, MidpointRounding.AwayFromZero);
        }
    }

    private JsonObject Card(PreviewBlock block)
    {
        JsonObject card = new JsonObject();
        card["key"] = block.Key;
        string offerId = ItemTrees.Text(block.Raw, "offerId");
        card["offer"] = offerId;
        card["purchaseImage"] = ItemTrees.Text(block.Raw, "purchasePopupImage");
        if (_itemGrids?[offerId] is JsonArray cells && cells.Count > 0)
        {
            card["inventory"] = cells.DeepClone();
        }
        card["x"] = block.X;
        card["y"] = block.Y;
        card["w"] = block.Columns;
        card["h"] = block.Rows;
        card["name"] = Name(block.Raw, "nameKey");
        card["subtitle"] = Name(block.Raw, "subtitleKey");
        card["extra"] = Name(block.Raw, "additionalSubtitleKey");
        card["badge"] = Name(block.Raw, "additionalSubtitleLabelKey");
        card["image"] = block.Raw["images"] is JsonArray images && images.Count > 0 ? images[0]?.ToString() ?? "" : "";
        card["moving"] = ItemTrees.Text(block.Raw, "movingImage");
        card["movingMode"] = ItemTrees.Text(block.Raw, "movingMode");
        card["count"] = ProjectFiles.Number(block.Raw, "itemsCount", 1);
        card["tags"] = block.Raw["tags"]?.DeepClone() ?? new JsonArray();
        AddPrice(card, ItemTrees.Text(block.Raw, "offerId"));
        return card;
    }

    private void AddTokenPreview(JsonObject card)
    {
        string id = ItemTrees.Text(card, "offer");
        if (_offers.TryGetValue(id, out JsonObject? offer))
        {
            card["description"] = Name(offer, "descriptionKey");
        }

        if (ItemTrees.Text(card, "key").Length > 0)
        {
            return;
        }
        if (_snapshot.TokenPacks != null)
        {
            if (_snapshot.TokenPacks.TryGetValue(id, out SnapshotTokenPack? pack))
            {
                card["tokenPack"] = new JsonObject
                {
                    ["kind"] = pack.Kind,
                    ["name"] = pack.Name,
                    ["count"] = pack.Count,
                };
                card["tokenIcon"] = pack.Icon;
            }
            return;
        }

        AddLegacyTokenPreview(card, id);
    }

    private static void AddLegacyTokenPreview(JsonObject card, string id)
    {
        string image = ItemTrees.Text(card, "image");
        if (image != "/files/shop/" + id + "card.webp")
        {
            return;
        }

        string name = ItemTrees.Text(card, "name");
        foreach (string kind in new string[] { "Task Skip", "Upgrade Skip", "Craft Skip" })
        {
            foreach (int count in new int[] { 1, 3, 5 })
            {
                string expected = count == 1 ? kind + " token" : count + " " + kind + " tokens";
                if (name == expected)
                {
                    card["tokenPack"] = new JsonObject { ["kind"] = kind, ["count"] = count };
                    card["tokenIcon"] = "/files/shop/" + id + "icon.webp";
                    return;
                }
            }
        }
    }

    private PreviewBlock? FindBlock(string offerId, List<PreviewBlock> shown)
    {
        foreach (PreviewBlock block in shown)
        {
            if (ItemTrees.Text(block.Raw, "offerId") == offerId)
            {
                return block;
            }
        }

        foreach (JsonObject tab in _menu)
        {
            foreach (PreviewBlock block in BlocksOf(ItemTrees.Text(tab, "id")))
            {
                if (ItemTrees.Text(block.Raw, "offerId") == offerId)
                {
                    return block;
                }
            }
        }

        return null;
    }

    private JsonObject? Product(string offerId, string tabId, List<PreviewBlock> shown)
    {
        PreviewBlock? block = FindBlock(offerId, shown);
        if (block == null || !_offers.TryGetValue(offerId, out JsonObject? offer))
        {
            return null;
        }

        JsonObject product = Card(block);
        product["category"] = Name(FindTab(tabId), "nameKey");
        string description = Name(offer, "descriptionKey");
        product["description"] = ItemTrees.Text(offer, "descriptionKey").Length > 0 ? description : Name(block.Raw, "subtitleKey");
        product["countable"] = ProjectFiles.Flag(block.Raw, "countable");
        product["tint"] = ItemTrees.Text(offer, "productTint");
        product["quantityLabel"] = ItemTrees.Text(_english, "common.labels.quantity");
        product["buyLabel"] = ItemTrees.Text(_english, "features.purchase.buttons.buy");

        JsonArray gallery = new JsonArray();
        foreach (JsonNode? node in offer["additionalDemonstrationItems"] as JsonArray ?? new JsonArray())
        {
            string type = ItemTrees.Text(node, "type");
            string url = ItemTrees.Text(node, "url");
            JsonObject picture = new JsonObject();
            picture["url"] = url.Length > 0 ? url : ItemTrees.Text(node, "imageUrl");
            picture["thumb"] = ItemTrees.Text(node, "thumbUrl");
            picture["sound"] = type == "Sound";
            picture["faction"] = ItemTrees.Text(node, "faction");
            picture["clips"] = node?["clips"]?.DeepClone();
            gallery.Add(picture);
        }
        if (gallery.Count == 0)
        {
            string wide = "";
            if (offer["detailImages"] is JsonArray details && details.Count > 0)
            {
                wide = ItemTrees.Text(details[0], "url");
            }
            if (wide.Length == 0)
            {
                wide = ItemTrees.Text(block.Raw, "purchasePopupImage");
            }
            JsonObject picture = new JsonObject();
            picture["url"] = wide;
            picture["thumb"] = wide;
            picture["sound"] = false;
            gallery.Add(picture);
        }
        product["gallery"] = gallery;
        product["contents"] = Parts(ProjectFiles.Flag(offer, "showBundleComposition") ? offer["items"] as JsonArray : null);
        product["related"] = Parts(ProjectFiles.Flag(offer, "showRelatedOffers") ? offer["relatedOffers"] as JsonArray : null);
        product["unlocks"] = Unlocks(offerId);
        return product;
    }

    private JsonArray Unlocks(string offerId)
    {
        JsonArray lines = new JsonArray();
        OfferModel? offer = _project.FindOffer(offerId);
        if (offer == null)
        {
            return lines;
        }

        foreach (TraderUnlockLine unlock in offer.TraderUnlocks)
        {
            string item = unlock.IsItem ? _snapshot.ItemName(unlock.Id) : unlock.Id;
            foreach (TraderOfferEntry entry in _snapshot.TraderOffers)
            {
                if (!unlock.IsItem && entry.Trader == unlock.Trader && entry.Id == unlock.Id)
                {
                    item = _snapshot.ItemName(entry.Tpl);
                }
            }

            JsonObject line = new JsonObject();
            line["trader"] = Snapshot.NameOf(_snapshot.Traders, unlock.Trader);
            line["item"] = item;
            lines.Add(line);
        }

        return lines;
    }

    private JsonArray Parts(JsonArray? list)
    {
        JsonArray parts = new JsonArray();
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is not JsonObject entry || ItemTrees.Text(entry, "id").Length == 0)
            {
                continue;
            }

            JsonObject part = new JsonObject();
            part["id"] = ItemTrees.Text(entry, "id");
            part["name"] = Name(entry, "nameKey");
            part["description"] = Name(entry, "descriptionKey");
            part["image"] = entry["images"] is JsonArray images && images.Count > 0 ? ItemTrees.Text(images[0], "url") : "";
            parts.Add(part);
        }

        return parts;
    }
}
