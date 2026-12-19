namespace ExpansionStore.Api;

public partial class StoreApi
{
    public bool StartSale(string addonId, int percent, TimeSpan duration, string tabId = "")
    {
        if (percent < 1 || percent > 99 || duration <= TimeSpan.Zero || string.IsNullOrWhiteSpace(addonId))
        {
            return false;
        }

        lock (_lock)
        {
            RemoveSale(addonId, tabId ?? "");
            _sales.Add(new StoreSale(addonId, tabId ?? "", percent, DateTime.UtcNow + duration));
            return true;
        }
    }

    public bool EndSale(string addonId, string tabId = "")
    {
        lock (_lock)
        {
            return RemoveSale(addonId, tabId ?? "");
        }
    }

    private bool RemoveSale(string addonId, string tabId)
    {
        for (int i = 0; i < _sales.Count; i++)
        {
            if (_sales[i].AddonId == addonId && _sales[i].TabId == tabId)
            {
                _sales.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    public List<StoreSale> GetSales()
    {
        lock (_lock)
        {
            DateTime now = DateTime.UtcNow;
            List<StoreSale> running = new List<StoreSale>();
            for (int i = _sales.Count - 1; i >= 0; i--)
            {
                if (_sales[i].Ends <= now)
                {
                    _sales.RemoveAt(i);
                }
                else
                {
                    running.Add(_sales[i]);
                }
            }
            return running;
        }
    }

    public bool AddCode(string code, int percent, int maxUses = 0, DateTime? until = null)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 32 || percent < 1 || percent > 100 || maxUses < 0)
        {
            return false;
        }

        string key = code.Trim().ToUpperInvariant();
        lock (_lock)
        {
            return _codes.TryAdd(key, new DiscountCode(key, percent, maxUses, until.HasValue ? until.Value.ToUniversalTime() : null));
        }
    }

    public bool RemoveCode(string code)
    {
        lock (_lock)
        {
            return _codes.Remove((code ?? "").Trim().ToUpperInvariant());
        }
    }

    public bool HasCodes()
    {
        DateTime now = DateTime.UtcNow;
        lock (_lock)
        {
            foreach (DiscountCode code in _codes.Values)
            {
                if (!code.Until.HasValue || code.Until.Value > now)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public DiscountCode? FindCode(string code)
    {
        lock (_lock)
        {
            return _codes.TryGetValue((code ?? "").Trim().ToUpperInvariant(), out DiscountCode? found) ? found : null;
        }
    }

    public bool SetPrice(string addonId, string cardId, int price, int oldPrice = 0)
    {
        lock (_lock)
        {
            string? offerId = FindOfferIdLocked(addonId, cardId);
            if (price < 1 || offerId == null)
            {
                return false;
            }

            _livePrices[offerId] = new LivePrice(price, oldPrice);
            return true;
        }
    }

    public bool ResetPrice(string addonId, string cardId)
    {
        lock (_lock)
        {
            string? offerId = FindOfferIdLocked(addonId, cardId);
            return offerId != null && _livePrices.Remove(offerId);
        }
    }

    public bool HideCard(string addonId, string cardId)
    {
        lock (_lock)
        {
            string? offerId = FindOfferIdLocked(addonId, cardId);
            if (offerId == null)
            {
                return false;
            }

            _hiddenCards.Add(offerId);
            return true;
        }
    }

    public bool ShowCard(string addonId, string cardId)
    {
        lock (_lock)
        {
            string? offerId = FindOfferIdLocked(addonId, cardId);
            if (offerId == null)
            {
                return false;
            }

            _hiddenCards.Remove(offerId);
            return true;
        }
    }

    public LivePrice? FindLivePrice(string offerId)
    {
        lock (_lock)
        {
            return _livePrices.TryGetValue(offerId, out LivePrice? price) ? price : null;
        }
    }

    public bool IsHidden(string offerId)
    {
        lock (_lock)
        {
            return _hiddenCards.Contains(offerId);
        }
    }

    public bool HasLiveChanges
    {
        get
        {
            lock (_lock)
            {
                return _livePrices.Count > 0 || _hiddenCards.Count > 0;
            }
        }
    }
}
