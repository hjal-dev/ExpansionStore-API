using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class OfferTools
{
    public static OfferModel Copy(OfferModel from)
    {
        OfferModel copy = new OfferModel();
        copy.Name = from.Name;
        copy.Subtitle = from.Subtitle;
        copy.Badge = from.Badge;
        copy.Description = from.Description;
        copy.Price = from.Price;
        copy.OldPrice = from.OldPrice;
        copy.RandomSale = from.RandomSale;
        copy.Tag = from.Tag;
        copy.Countable = from.Countable;
        copy.ProductTint = from.ProductTint;
        copy.Ratio = from.Ratio;
        copy.Card = from.Card;
        copy.Wide = from.Wide;
        copy.Purchase = from.Purchase;
        copy.Moving = from.Moving;
        copy.MovingRepeats = from.MovingRepeats;
        copy.MorePictures.AddRange(from.MorePictures);
        copy.BearVoicePreviews.AddRange(from.BearVoicePreviews);
        copy.UsecVoicePreviews.AddRange(from.UsecVoicePreviews);
        copy.PicturesEdited = from.MorePictures.Count > 0;
        copy.IsGroup = from.IsGroup;
        copy.PartsEdited = from.IsGroup;
        copy.Gift = from.Gift;
        copy.StashRows = from.StashRows;
        copy.Feature = from.Feature;
        foreach (TraderUnlockLine unlock in from.TraderUnlocks)
        {
            copy.TraderUnlocks.Add(
                new TraderUnlockLine
                {
                    Trader = unlock.Trader,
                    Id = unlock.Id,
                    IsItem = unlock.IsItem,
                    HideOnFlea = unlock.HideOnFlea,
                }
            );
        }
        copy.FoundInRaid = from.FoundInRaid;
        copy.Exchange = from.Exchange;
        copy.RequiresMod = from.RequiresMod;
        copy.Level = from.Level;
        copy.MaxLevel = from.MaxLevel;
        copy.Prestige = from.Prestige;
        copy.HideoutArea = from.HideoutArea;
        copy.HideoutLevel = from.HideoutLevel;
        copy.CoveredOffers.AddRange(from.CoveredOffers);
        copy.OwnedOffers.AddRange(from.OwnedOffers);
        AddGives(copy, from);

        foreach (PartLine part in from.Parts)
        {
            PartLine line = new PartLine();
            line.OfferId = part.Linked ? part.OfferId : Ids.NewId();
            line.Linked = part.Linked;
            line.Gives = part.Gives;
            line.Name = part.Name;
            line.Description = part.Description;
            line.Picture = part.Picture;
            copy.Parts.Add(line);
        }
        foreach (TraderLine trader in from.Traders)
        {
            copy.Traders.Add(new TraderLine { Id = trader.Id, LoyaltyLevel = trader.LoyaltyLevel });
        }
        foreach (CustomLine line in from.CustomLocks)
        {
            copy.CustomLocks.Add(new CustomLine { Kind = line.Kind, Data = (JsonObject)line.Data.DeepClone() });
        }

        return copy;
    }

    public static void AddGives(OfferModel into, OfferModel from)
    {
        foreach (ItemLine line in from.Items)
        {
            into.Items.Add(new ItemLine { Tpl = line.Tpl, Count = line.Count });
        }
        foreach (TreeLine line in from.Trees)
        {
            into.Trees.Add(new TreeLine { Items = ItemTrees.WithFreshIds(line.Items) });
        }
        foreach (CustomizationLine line in from.Customizations)
        {
            if (!HasCustomization(into, line.Id))
            {
                into.Customizations.Add(new CustomizationLine { Id = line.Id, Type = line.Type });
            }
        }
        foreach (KeyValuePair<string, int> token in from.Tokens)
        {
            into.Tokens.TryGetValue(token.Key, out int count);
            into.Tokens[token.Key] = count + token.Value;
        }
        foreach (CustomLine line in from.Custom)
        {
            into.Custom.Add(new CustomLine { Kind = line.Kind, Data = (JsonObject)line.Data.DeepClone() });
        }
    }

    public static bool HasCustomization(OfferModel offer, string id)
    {
        foreach (CustomizationLine line in offer.Customizations)
        {
            if (line.Id == id)
            {
                return true;
            }
        }

        return false;
    }

    public static OfferModel MakeKit(KitEntry kit)
    {
        OfferModel offer = new OfferModel();
        offer.Name = kit.Name;
        offer.Description = kit.Description;
        offer.Price = kit.Price;
        offer.FoundInRaid = true;
        foreach (KitItemEntry item in kit.Items)
        {
            offer.Items.Add(new ItemLine { Tpl = item.Tpl, Count = item.Count });
        }
        if (kit.Level > 0)
        {
            offer.HideoutArea = kit.Area;
            offer.HideoutLevel = kit.Level;
        }
        return offer;
    }

    public static OfferModel MakeLink(OfferModel source)
    {
        OfferModel link = new OfferModel();
        link.Id = source.Id;
        link.Linked = true;
        link.Source = source;
        link.Ratio = source.Ratio;
        link.Card = source.Card;
        return link;
    }

    private static ItemLine? FindItem(OfferModel offer, string tpl)
    {
        foreach (ItemLine line in offer.Items)
        {
            if (line.Tpl == tpl)
            {
                return line;
            }
        }

        return null;
    }

    private static TreeLine? FindTree(OfferModel offer, string rootTpl)
    {
        foreach (TreeLine line in offer.Trees)
        {
            if (line.RootTpl == rootTpl)
            {
                return line;
            }
        }

        return null;
    }

    private static CustomLine? FindCustom(OfferModel offer, string kind)
    {
        foreach (CustomLine line in offer.Custom)
        {
            if (line.Kind == kind)
            {
                return line;
            }
        }

        return null;
    }
}
