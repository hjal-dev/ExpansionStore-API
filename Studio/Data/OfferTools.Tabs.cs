using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public static partial class OfferTools
{
    public static TabModel CopyTab(TabModel from)
    {
        TabModel copy = new TabModel();
        copy.Name = from.Name + " (copy)";
        copy.ParentId = from.ParentId;
        copy.Order = from.Order + 1;
        copy.Icon = from.Icon;
        copy.SelectedIcon = from.SelectedIcon;
        copy.PageId = from.PageId == null ? null : Ids.NewId();

        Dictionary<string, string> newIds = new Dictionary<string, string>();
        foreach (OfferModel offer in from.Offers)
        {
            OfferModel card;
            if (offer.Linked)
            {
                card = MakeLink(offer.Shown);
                card.Id = offer.Id;
                card.Source = offer.Source;
                card.Ratio = offer.Ratio;
                card.Card = offer.Card;
                card.RawBlock = (JsonObject)offer.RawBlock.DeepClone();
            }
            else
            {
                card = Copy(offer);
                newIds[offer.Id] = card.Id;
            }

            card.X = offer.X;
            card.Y = offer.Y;
            copy.Offers.Add(card);
        }

        foreach (OfferModel card in copy.Offers)
        {
            if (card.Linked)
            {
                if (newIds.TryGetValue(card.Id, out string? newId))
                {
                    card.Id = newId;
                    card.Source = FindIn(copy, newId);
                }
                continue;
            }

            foreach (PartLine part in card.Parts)
            {
                part.OfferId = newIds.GetValueOrDefault(part.OfferId, part.OfferId);
            }
            SwapIds(card.CoveredOffers, newIds);
            SwapIds(card.OwnedOffers, newIds);
        }

        return copy;
    }

    private static OfferModel? FindIn(TabModel tab, string id)
    {
        foreach (OfferModel offer in tab.Offers)
        {
            if (offer.Id == id && !offer.Linked)
            {
                return offer;
            }
        }

        return null;
    }

    private static void SwapIds(List<string> ids, Dictionary<string, string> newIds)
    {
        for (int i = 0; i < ids.Count; i++)
        {
            ids[i] = newIds.GetValueOrDefault(ids[i], ids[i]);
        }
    }

    public static int RemoveOffer(TabProject project, TabModel tab, OfferModel offer)
    {
        tab.Offers.Remove(offer);
        if (offer.Linked)
        {
            return 0;
        }

        int links = 0;
        foreach (TabModel other in project.Tabs)
        {
            for (int i = other.Offers.Count - 1; i >= 0; i--)
            {
                if (other.Offers[i].Source == offer)
                {
                    other.Offers.RemoveAt(i);
                    links++;
                }
            }

            foreach (OfferModel card in other.Offers)
            {
                foreach (PartLine part in card.Parts)
                {
                    if (part.Linked && part.OfferId == offer.Id)
                    {
                        part.Linked = false;
                        part.OfferId = Ids.NewId();
                        part.Name = offer.Name;
                        part.Description = offer.Description;
                        part.Picture = offer.Card;
                        card.PartsEdited = true;
                    }
                }
                card.CoveredOffers.Remove(offer.Id);
                card.OwnedOffers.Remove(offer.Id);
            }
        }

        return links;
    }
}
