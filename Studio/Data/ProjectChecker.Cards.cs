using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public partial class ProjectChecker
{
    private void CheckTraderUnlocks(OfferModel offer)
    {
        if (offer.TraderUnlocks.Count > 0 && offer.Countable)
        {
            Error("a trader unlock is bought once, so switch off 'Can be bought again'.");
        }

        foreach (TraderUnlockLine unlock in offer.TraderUnlocks)
        {
            if (!Contains(_snapshot.Traders, unlock.Trader))
            {
                Error("trader " + unlock.Trader + " isn't on this server.");
                continue;
            }

            string trader = Snapshot.NameOf(_snapshot.Traders, unlock.Trader);
            if (unlock.Id.Length == 0)
            {
                Error("the unlock at " + trader + " has no offer or item yet.");
                continue;
            }

            bool found = false;
            foreach (TraderOfferEntry entry in _snapshot.TraderOffers)
            {
                if (entry.Trader == unlock.Trader && (unlock.IsItem ? entry.Tpl == unlock.Id : entry.Id == unlock.Id))
                {
                    found = true;
                    break;
                }
            }
            if (!found && _snapshot.TraderOffers.Count > 0)
            {
                Warn(
                    trader
                        + " doesn't sell "
                        + (unlock.IsItem ? "item " : "offer ")
                        + unlock.Id
                        + " on this server, so nothing gets unlocked."
                );
            }
        }
    }

    private void CheckOffer(TabModel tab, OfferModel offer)
    {
        if (!tab.IsFree(offer, offer.X, offer.Y))
        {
            Error("the card overlaps another one or sticks out of the page.");
        }
        if (offer.Linked)
        {
            if (offer.Source == null && (tab.IsPlacement || !OfferExists(offer.Id, offer)))
            {
                Error("this card shows an offer that isn't in the add-on any more.");
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(offer.Name))
        {
            Error("the offer has no name.");
        }
        if (!Ids.IsValid(offer.Id) || !_ids.Add(offer.Id))
        {
            Error("its id is broken or used twice.");
        }
        foreach (OfferEntry other in _snapshot.Offers)
        {
            if (other.Id == offer.Id && other.AddonId != _project.Id)
            {
                Error("the store already has an offer with this id ('" + other.Name + "').");
            }
        }
        if (offer.Price < 1)
        {
            Error("the price has to be 1 TarCoin or more.");
        }
        if (tab.TargetTabId == Snapshot.TokensTabId)
        {
            if (offer.Tokens.Count != 1)
            {
                Error("a Tokens offer needs exactly one token type.");
            }
            foreach ((string token, int count) in offer.Tokens)
            {
                if (count < 1)
                {
                    Error("the token quantity must be positive.");
                }
                if (Snapshot.NameOf(_snapshot.Tokens, token) == token)
                {
                    Warn("the token must be registered by a mod before this offer appears.");
                }
            }
        }
        if (offer.GivesNothing)
        {
            Error("it doesn't give anything yet.");
        }

        if (offer.OldPrice > 0 && offer.OldPrice <= offer.Price)
        {
            Error("the price before the sale has to be higher than the price.");
        }
        if (offer.RandomSale && offer.OldPrice > offer.Price)
        {
            Warn("it already has a sale price, so the store never picks it for a random sale.");
        }
        if (offer.RandomSale && offer.Exchange)
        {
            Warn("it's an exchange card, so the store never picks it for a random sale.");
        }
        if (offer.RandomSale && tab.TargetTabId == Snapshot.TokensTabId)
        {
            Warn("cards in the Tokens tab never go on a random sale.");
        }
        if (offer.Card == null)
        {
            Warn("it has no picture. Studio adds a plain background when you save.");
        }
        else if (offer.Card.File == null || !System.IO.File.Exists(offer.Card.File))
        {
            Error("its card picture is missing.");
        }

        CheckGroup(offer);
        CheckItems(offer);
        CheckOtherRewards(offer);
        CheckLocks(offer);
    }

    private void CheckGroup(OfferModel offer)
    {
        if (!offer.IsGroup)
        {
            return;
        }

        if (offer.Parts.Count < 2)
        {
            Warn("a group card with fewer than two things in it looks like a normal card.");
        }
        foreach (string missing in OfferTools.MissingFromGroup(offer, _project, _snapshot))
        {
            Error(
                "it shows "
                    + missing
                    + " as part of the group, but the user doesn't get it. Press 'Update from its cards' on the Gives tab."
            );
        }
        foreach (PartLine part in offer.Parts)
        {
            if (string.IsNullOrWhiteSpace(part.Name) && !part.Linked)
            {
                Warn("a part of the group has no name.");
            }
        }
    }

    private void CheckItems(OfferModel offer)
    {
        foreach (ItemLine line in offer.Items)
        {
            if (line.Count < 1)
            {
                Error(_snapshot.ItemName(line.Tpl) + " has a count below 1.");
            }

            if (_snapshot.FindItem(line.Tpl) == null)
            {
                Error("item " + line.Tpl + " isn't on this server.");
            }
            else if (_snapshot.FindDefaultPreset(line.Tpl) != null)
            {
                Warn(_snapshot.ItemName(line.Tpl) + " will arrive without its parts. Remove it and add it again to get it complete.");
            }
        }

        int equipment = 0;
        foreach (TreeLine tree in offer.Trees)
        {
            if (tree.RootTpl == ItemTrees.EquipmentTpl)
            {
                equipment++;
            }

            foreach (JsonNode? part in tree.Items)
            {
                if (_snapshot.FindItem(ItemTrees.TplOf(part)) == null)
                {
                    Error("a part of " + _snapshot.ItemName(tree.RootTpl) + " isn't on this server (" + ItemTrees.TplOf(part) + ").");
                    break;
                }
            }
        }

        if (equipment > 1)
        {
            Error("an offer can hold only one full equipment build.");
        }
    }

    private void CheckOtherRewards(OfferModel offer)
    {
        foreach (CustomizationLine line in offer.Customizations)
        {
            if (_snapshot.FindCustomization(line.Id) == null)
            {
                Error("clothing or style " + line.Id + " isn't on this server.");
            }
        }

        bool onlyStyles =
            offer.Customizations.Count > 0
            && offer.Items.Count == 0
            && offer.Trees.Count == 0
            && offer.Tokens.Count == 0
            && offer.Custom.Count == 0
            && offer.StashRows == 0;
        if (onlyStyles && offer.Countable)
        {
            Warn("clothing and styles can only be owned once, so switch off 'Can be bought again'.");
        }

        if (offer.Gift.Length > 0)
        {
            if (!Contains(_snapshot.Gifts, offer.Gift))
            {
                Error("gift code " + offer.Gift + " isn't on this server.");
            }
            if (offer.Countable)
            {
                Error("a gift code works once per profile, so switch off 'Can be bought again'.");
            }
        }

        if (offer.StashRows < 0)
        {
            Error("stash lines can't be negative.");
        }

        if (offer.Feature && offer.Countable)
        {
            Error("a feature is unlocked once, so switch off 'Can be bought again'.");
        }

        CheckTraderUnlocks(offer);

        foreach (KeyValuePair<string, int> token in offer.Tokens)
        {
            if (token.Value < 1 || !Contains(_snapshot.Tokens, token.Key))
            {
                Error("token " + token.Key + " is unknown or has a count below 1.");
            }
        }

        foreach (CustomLine line in offer.Custom)
        {
            if (!Contains(_snapshot.RewardKinds, line.Kind))
            {
                Error("no installed mod adds the reward '" + line.Kind + "'.");
            }
        }

        foreach (string covered in offer.CoveredOffers)
        {
            if (!OfferExists(covered, offer))
            {
                Error("it counts as owning an offer that doesn't exist (" + covered + ").");
            }
        }
    }

    private void CheckLocks(OfferModel offer)
    {
        if (offer.MaxLevel > 0 && offer.Level >= offer.MaxLevel)
        {
            Error("the two level locks contradict each other, so nobody could buy it.");
        }

        foreach (TraderLine trader in offer.Traders)
        {
            if (!Contains(_snapshot.Traders, trader.Id))
            {
                Error("trader " + trader.Id + " isn't on this server.");
            }
        }

        foreach (string owned in offer.OwnedOffers)
        {
            if (!OfferExists(owned, offer))
            {
                Error("it needs an offer that doesn't exist (" + owned + ").");
            }
        }

        foreach (CustomLine line in offer.CustomLocks)
        {
            if (!Contains(_snapshot.RequirementKinds, line.Kind))
            {
                Error("no installed mod adds the lock '" + line.Kind + "'.");
            }
        }
    }

    private bool OfferExists(string id, OfferModel asking)
    {
        if (id == asking.Id)
        {
            return false;
        }

        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Id == id)
                {
                    return true;
                }
            }
        }

        foreach (OfferEntry offer in _snapshot.Offers)
        {
            if (offer.Id == id)
            {
                return offer.AddonId != _project.Id;
            }
        }

        return false;
    }
}
