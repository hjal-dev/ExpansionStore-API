namespace ExpansionStore.App.Data;

public static partial class OfferTools
{
    public static void AddCardToGroup(OfferModel group, OfferModel card)
    {
        foreach (PartLine part in group.Parts)
        {
            if (part.OfferId == card.Id)
            {
                return;
            }
        }

        AddGives(group, card);
        group.StashRows += card.StashRows;
        if (group.Gift.Length == 0)
        {
            group.Gift = card.Gift;
        }
        PartLine line = new PartLine();
        line.OfferId = card.Id;
        line.Linked = true;
        line.Name = card.Name;
        group.Parts.Add(line);
    }

    public static void AddMissing(OfferModel group, OfferModel card)
    {
        OfferModel missing = new OfferModel();
        foreach (CustomizationLine line in card.Customizations)
        {
            missing.Customizations.Add(line);
        }
        foreach (ItemLine line in card.Items)
        {
            if (FindItem(group, line.Tpl) == null)
            {
                missing.Items.Add(line);
            }
        }
        foreach (TreeLine line in card.Trees)
        {
            if (FindTree(group, line.RootTpl) == null)
            {
                missing.Trees.Add(line);
            }
        }
        foreach (KeyValuePair<string, int> token in card.Tokens)
        {
            if (!group.Tokens.ContainsKey(token.Key))
            {
                missing.Tokens[token.Key] = token.Value;
            }
        }
        foreach (CustomLine line in card.Custom)
        {
            if (FindCustom(group, line.Kind) == null)
            {
                missing.Custom.Add(line);
            }
        }

        AddGives(group, missing);
        if (group.StashRows == 0)
        {
            group.StashRows = card.StashRows;
        }
        if (group.Gift.Length == 0)
        {
            group.Gift = card.Gift;
        }
    }

    public static void RemoveGives(OfferModel group, OfferModel card)
    {
        foreach (CustomizationLine line in card.Customizations)
        {
            for (int i = group.Customizations.Count - 1; i >= 0; i--)
            {
                if (group.Customizations[i].Id == line.Id)
                {
                    group.Customizations.RemoveAt(i);
                }
            }
        }
        foreach (ItemLine line in card.Items)
        {
            ItemLine? own = FindItem(group, line.Tpl);
            if (own != null)
            {
                own.Count -= line.Count;
                if (own.Count < 1)
                {
                    group.Items.Remove(own);
                }
            }
        }
        foreach (TreeLine line in card.Trees)
        {
            TreeLine? own = FindTree(group, line.RootTpl);
            if (own != null)
            {
                group.Trees.Remove(own);
            }
        }
        foreach (KeyValuePair<string, int> token in card.Tokens)
        {
            if (group.Tokens.TryGetValue(token.Key, out int count))
            {
                group.Tokens[token.Key] = count - token.Value;
                if (count <= token.Value)
                {
                    group.Tokens.Remove(token.Key);
                }
            }
        }
        foreach (CustomLine line in card.Custom)
        {
            CustomLine? own = FindCustom(group, line.Kind);
            if (own != null)
            {
                group.Custom.Remove(own);
            }
        }
        group.StashRows = Math.Max(0, group.StashRows - card.StashRows);
    }

    private static Dictionary<string, string> GivesOf(OfferModel offer, Snapshot snapshot)
    {
        Dictionary<string, string> gives = new Dictionary<string, string>();
        foreach (CustomizationLine line in offer.Customizations)
        {
            gives["style:" + line.Id] = snapshot.FindCustomization(line.Id)?.Name ?? line.Id;
        }
        foreach (TreeLine line in offer.Trees)
        {
            gives["build:" + line.RootTpl] = line.RootTpl == ItemTrees.EquipmentTpl ? "Equipment build" : snapshot.ItemName(line.RootTpl);
        }
        foreach (ItemLine line in offer.Items)
        {
            gives["item:" + line.Tpl] = snapshot.ItemName(line.Tpl);
        }
        foreach (string token in offer.Tokens.Keys)
        {
            gives["token:" + token] = Snapshot.NameOf(snapshot.Tokens, token);
        }
        foreach (CustomLine line in offer.Custom)
        {
            gives["custom:" + line.Kind] = Snapshot.NameOf(snapshot.RewardKinds, line.Kind);
        }
        if (offer.StashRows > 0)
        {
            gives["stash:"] = "Stash lines";
        }
        if (offer.Gift.Length > 0)
        {
            gives["gift:" + offer.Gift] = "Gift code " + offer.Gift;
        }

        return gives;
    }

    public static void SyncParts(OfferModel group, TabProject project, Snapshot snapshot)
    {
        group.PartsEdited = true;
        if (!group.IsGroup)
        {
            return;
        }

        Dictionary<string, string> missing = GivesOf(group, snapshot);
        foreach (PartLine part in group.Parts)
        {
            OfferModel? card = part.Linked ? project.FindOffer(part.OfferId) : null;
            if (card == null)
            {
                continue;
            }

            foreach (string key in GivesOf(card, snapshot).Keys)
            {
                missing.Remove(key);
            }
        }

        List<PartLine> kept = new List<PartLine>();
        foreach (PartLine part in group.Parts)
        {
            if (part.Linked)
            {
                if (project.FindOffer(part.OfferId) != null)
                {
                    kept.Add(part);
                }
            }
            else if (part.Gives.Length == 0 || missing.Remove(part.Gives))
            {
                kept.Add(part);
            }
        }

        foreach (KeyValuePair<string, string> pair in missing)
        {
            PartLine part = new PartLine();
            part.Gives = pair.Key;
            part.Name = pair.Value;
            part.Picture = ImageTool.MakePlainCard(pair.Value, 700, 700);
            kept.Add(part);
        }

        group.Parts = kept;
    }

    public static List<string> MissingFromGroup(OfferModel group, TabProject project, Snapshot snapshot)
    {
        Dictionary<string, string> given = GivesOf(group, snapshot);
        List<string> missing = new List<string>();
        foreach (PartLine part in group.Parts)
        {
            OfferModel? card = part.Linked ? project.FindOffer(part.OfferId) : null;
            if (card == null)
            {
                continue;
            }

            foreach (KeyValuePair<string, string> pair in GivesOf(card, snapshot))
            {
                if (!given.ContainsKey(pair.Key))
                {
                    missing.Add(pair.Value);
                }
            }
        }

        return missing;
    }
}
