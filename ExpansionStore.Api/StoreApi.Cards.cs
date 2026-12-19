using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Api;

public partial class StoreApi
{
    public void ReportPurchase(MongoId sessionId, StorePurchase purchase)
    {
        Action<MongoId, StorePurchase>? handlers = OnPurchased;
        if (handlers == null)
        {
            return;
        }

        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<MongoId, StorePurchase>)handler)(sessionId, purchase);
            }
            catch (Exception error)
            {
                string message = "an OnPurchased handler in " + handler.Method.DeclaringType?.FullName + " failed: " + error.Message;
                if (_warn != null)
                {
                    _warn(message);
                }
            }
        }
    }

    public StoreCard? FindCard(string offerId)
    {
        lock (_lock)
        {
            if (_cardsByOffer == null)
            {
                if (!_closed)
                {
                    return null;
                }

                _cardsByOffer = new Dictionary<string, StoreCard>();
                foreach (StoreAddon addon in _addons)
                {
                    foreach (StoreTab tab in addon.Tabs)
                    {
                        AddToIndex(tab.Cards);
                    }
                    foreach (StoreSection section in addon.Placements)
                    {
                        AddToIndex(section.Cards);
                    }
                }
            }

            return _cardsByOffer.TryGetValue(offerId, out StoreCard? card) ? card : null;
        }
    }

    private void AddToIndex(List<StoreCard> cards)
    {
        foreach (StoreCard card in cards)
        {
            _cardsByOffer![card.OfferId] = card;
        }
    }

    public List<StoreCard> GetTabCards(string addonId, string tabId)
    {
        lock (_lock)
        {
            foreach (StoreAddon addon in _addons)
            {
                if (addon.Id != addonId)
                {
                    continue;
                }

                foreach (StoreTab tab in addon.Tabs)
                {
                    if (tab.Id == tabId)
                    {
                        return new List<StoreCard>(tab.Cards);
                    }
                }
            }
        }

        return new List<StoreCard>();
    }

    public bool IsCodeAddon(string addonId)
    {
        lock (_lock)
        {
            foreach (StoreAddon addon in _addons)
            {
                if (addon.Id == addonId)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public bool Owns(MongoId sessionId, string addonId, string cardId)
    {
        string? offerId = FindOfferId(addonId, cardId);
        return offerId != null && _backend != null && _backend.Owns(sessionId, offerId);
    }

    public List<string> GetOwnedCards(MongoId sessionId, string addonId)
    {
        List<string> result = new List<string>();
        if (_backend == null)
        {
            return result;
        }

        HashSet<string> owned = new HashSet<string>(_backend.GetOwnedOffers(sessionId));
        StoreAddon? code = FindAddon(addonId);
        if (code != null)
        {
            foreach (string cardId in code.CardIds())
            {
                if (owned.Contains(StoreIds.Card(addonId, cardId)))
                {
                    result.Add(cardId);
                }
            }
            return result;
        }

        foreach (string offerId in _backend.FindAddonOffers(addonId))
        {
            if (owned.Contains(offerId))
            {
                result.Add(offerId);
            }
        }

        return result;
    }

    public CardResult GrantCard(MongoId sessionId, string addonId, string cardId, string reason, string requestId)
    {
        string? offerId = FindOfferId(addonId, cardId);
        if (offerId == null)
        {
            return Fail("unknown_card", "no card '" + cardId + "' in add-on '" + addonId + "'");
        }

        if (_backend == null)
        {
            return Fail("not_ready", "the store isn't ready yet, give cards after the server has loaded");
        }

        return _backend.GrantCard(sessionId, offerId, reason ?? "", requestId ?? "");
    }

    private StoreAddon? FindAddon(string addonId)
    {
        lock (_lock)
        {
            foreach (StoreAddon addon in _addons)
            {
                if (addon.Id == addonId)
                {
                    return addon;
                }
            }
        }

        return null;
    }

    public string? FindOfferId(string addonId, string cardId)
    {
        StoreAddon? addon = FindAddon(addonId);
        if (addon != null)
        {
            return addon.HasCard(cardId) ? StoreIds.Card(addonId, cardId) : null;
        }

        return _backend == null ? null : _backend.FindOfferId(addonId, cardId);
    }

    private string FindName(string addonId)
    {
        lock (_lock)
        {
            foreach (StoreAddon addon in _addons)
            {
                if (addon.Id == addonId)
                {
                    return addon.Name;
                }
            }

            foreach (TarCoinEarnings earnings in _earnings)
            {
                if (earnings.Id == addonId)
                {
                    return earnings.Name;
                }
            }
        }

        return addonId;
    }

    private string? FindOfferIdLocked(string addonId, string cardId)
    {
        foreach (StoreAddon addon in _addons)
        {
            if (addon.Id == addonId)
            {
                return addon.HasCard(cardId) ? StoreIds.Card(addonId, cardId) : null;
            }
        }

        return _backend == null ? null : _backend.FindOfferId(addonId, cardId);
    }
}
