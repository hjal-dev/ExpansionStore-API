using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class ProjectFiles
{
    private static JsonObject BuildGrants(TabProject project)
    {
        JsonObject root = (JsonObject)project.RawGrants.DeepClone();
        JsonObject offers = new JsonObject();
        HashSet<string> written = new HashSet<string>();

        foreach (TabModel tab in project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (!offer.Linked && written.Add(offer.Id))
                {
                    offers[offer.Id] = BuildGrant(offer);
                }
            }
        }

        foreach (KeyValuePair<string, JsonNode?> old in root["offers"] as JsonObject ?? new JsonObject())
        {
            if (!written.Contains(old.Key) && !project.LoadedIds.Contains(old.Key))
            {
                offers[old.Key] = old.Value?.DeepClone();
            }
        }

        root["version"] = 1;
        root["offers"] = offers;
        return root;
    }

    private static JsonObject BuildGrant(OfferModel offer)
    {
        JsonObject grant = (JsonObject)offer.RawGrant.DeepClone();
        grant["name"] = offer.Name;
        AddIfMissing(grant, "kind", "api");
        grant["countable"] = offer.Countable;

        JsonArray items = new JsonArray();
        foreach (ItemLine line in offer.Items)
        {
            JsonObject item = new JsonObject();
            item["tpl"] = line.Tpl;
            item["count"] = line.Count;
            items.Add(item);
        }
        SetOrRemove(grant, "items", items, items.Count > 0);

        JsonArray tree = BuildTree(offer);
        SetOrRemove(grant, "itemTree", tree, tree.Count > 0);

        Dictionary<string, JsonObject> oldCustomizations = IndexById(grant["customizations"] as JsonArray);
        JsonArray customizations = new JsonArray();
        foreach (CustomizationLine line in offer.Customizations)
        {
            JsonObject item = oldCustomizations.TryGetValue(line.Id, out JsonObject? old) ? (JsonObject)old.DeepClone() : new JsonObject();
            item["id"] = line.Id;
            item["type"] = line.Type;
            AddIfMissing(item, "from", "api");
            customizations.Add(item);
        }
        SetOrRemove(grant, "customizations", customizations, customizations.Count > 0);

        JsonObject tokens = new JsonObject();
        foreach (KeyValuePair<string, int> token in offer.Tokens)
        {
            tokens[token.Key] = token.Value;
        }
        SetOrRemove(grant, "tokens", tokens, tokens.Count > 0);
        List<string> covered = new List<string>(offer.CoveredOffers);
        foreach (PartLine part in offer.Parts)
        {
            if (offer.PartsEdited && part.Linked && !covered.Contains(part.OfferId))
            {
                covered.Add(part.OfferId);
            }
        }
        SetOrRemove(grant, "coveredOffers", Texts(covered), covered.Count > 0);
        SetOrRemove(grant, "custom", BuildCustom(offer.Custom), offer.Custom.Count > 0);
        SetOrRemove(grant, "gift", offer.Gift, offer.Gift.Length > 0);
        SetOrRemove(grant, "stashRows", offer.StashRows, offer.StashRows != 0);
        JsonArray unlocks = new JsonArray();
        foreach (TraderUnlockLine unlock in offer.TraderUnlocks)
        {
            JsonObject entry = new JsonObject();
            entry["trader"] = unlock.Trader;
            entry["offer"] = unlock.IsItem ? "" : unlock.Id;
            entry["item"] = unlock.IsItem ? unlock.Id : "";
            entry["hideOnFlea"] = unlock.HideOnFlea;
            unlocks.Add(entry);
        }
        SetOrRemove(grant, "traderUnlocks", unlocks, offer.TraderUnlocks.Count > 0);
        SetOrRemove(grant, "feature", true, offer.Feature);
        SetOrRemove(grant, "randomSale", true, offer.RandomSale);
        SetOrRemove(grant, "foundInRaid", true, offer.FoundInRaid);
        SetOrRemove(grant, "exchange", true, offer.Exchange);
        SetOrRemove(grant, "requiresMod", offer.RequiresMod, offer.RequiresMod.Length > 0);

        JsonObject locks = grant["requirements"] is JsonObject oldLocks ? (JsonObject)oldLocks.DeepClone() : new JsonObject();
        bool hasArea = offer.HideoutArea >= 0 && offer.HideoutLevel > 0;
        SetOrRemove(locks, "level", offer.Level, offer.Level > 0);
        SetOrRemove(locks, "maxLevel", offer.MaxLevel, offer.MaxLevel > 0);
        SetOrRemove(locks, "prestige", offer.Prestige, offer.Prestige > 0);
        SetOrRemove(locks, "hideoutArea", offer.HideoutArea, hasArea);
        SetOrRemove(locks, "hideoutLevel", offer.HideoutLevel, hasArea);
        JsonArray traders = new JsonArray();
        foreach (TraderLine trader in offer.Traders)
        {
            JsonObject item = new JsonObject();
            item["id"] = trader.Id;
            item["loyaltyLevel"] = trader.LoyaltyLevel;
            traders.Add(item);
        }
        SetOrRemove(locks, "traders", traders, traders.Count > 0);
        SetOrRemove(locks, "ownedOffers", Texts(offer.OwnedOffers), offer.OwnedOffers.Count > 0);
        SetOrRemove(locks, "custom", BuildCustom(offer.CustomLocks), offer.CustomLocks.Count > 0);
        SetOrRemove(grant, "requirements", locks, locks.Count > 0);
        return grant;
    }

    private static JsonArray BuildTree(OfferModel offer)
    {
        JsonArray tree = new JsonArray();
        foreach (TreeLine line in offer.Trees)
        {
            if (line.RootTpl == ItemTrees.EquipmentTpl)
            {
                AddAll(tree, line.Items);
            }
        }

        foreach (TreeLine line in offer.Trees)
        {
            if (line.RootTpl != ItemTrees.EquipmentTpl)
            {
                AddAll(tree, line.Items);
            }
        }

        return tree;
    }

    private static void AddAll(JsonArray into, JsonArray from)
    {
        foreach (JsonNode? node in from)
        {
            into.Add(node?.DeepClone());
        }
    }

    private static JsonArray BuildCustom(List<CustomLine> lines)
    {
        JsonArray list = new JsonArray();
        foreach (CustomLine line in lines)
        {
            JsonObject item = new JsonObject();
            item["kind"] = line.Kind;
            item["data"] = line.Data.DeepClone();
            list.Add(item);
        }

        return list;
    }
}
