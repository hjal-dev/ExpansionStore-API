using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private void ShowTraderUnlocks()
    {
        foreach (TraderUnlockLine unlock in _offer.TraderUnlocks.ToArray())
        {
            Ui.Row(
                _rewards,
                "Unlocks at " + Snapshot.NameOf(_snapshot.Traders, unlock.Trader) + ": " + UnlockName(unlock),
                unlock.IsItem ? "Every offer of item " + unlock.Id : "Offer " + unlock.Id,
                delegate
                {
                    _offer.TraderUnlocks.Remove(unlock);
                    RewardsChanged();
                }
            );
            Ui.Toggle(
                _rewards,
                "Hide it on the flea market until unlocked",
                unlock.HideOnFlea,
                delegate(bool on)
                {
                    unlock.HideOnFlea = on;
                    Edited?.Invoke();
                }
            );
            Ui.Toggle(
                _rewards,
                "Unlock every offer of this item at this trader",
                unlock.IsItem,
                delegate(bool on)
                {
                    SwitchUnlockKind(unlock, on);
                    RewardsChanged();
                },
                "Off: only this one offer"
            );
        }
    }

    private string UnlockName(TraderUnlockLine unlock)
    {
        foreach (TraderOfferEntry entry in _snapshot.TraderOffers)
        {
            if (entry.Trader != unlock.Trader)
            {
                continue;
            }
            if (unlock.IsItem && entry.Tpl == unlock.Id)
            {
                return _snapshot.ItemName(entry.Tpl);
            }
            if (!unlock.IsItem && entry.Id == unlock.Id)
            {
                return _snapshot.ItemName(entry.Tpl) + (entry.Price.Length > 0 ? " (" + entry.Price + ")" : "");
            }
        }

        return unlock.IsItem ? _snapshot.ItemName(unlock.Id) : unlock.Id;
    }

    private void SwitchUnlockKind(TraderUnlockLine unlock, bool toItem)
    {
        foreach (TraderOfferEntry entry in _snapshot.TraderOffers)
        {
            if (entry.Trader != unlock.Trader)
            {
                continue;
            }
            if (toItem && !unlock.IsItem && entry.Id == unlock.Id)
            {
                unlock.Id = entry.Tpl;
                unlock.IsItem = true;
                return;
            }
            if (!toItem && unlock.IsItem && entry.Tpl == unlock.Id)
            {
                unlock.Id = entry.Id;
                unlock.IsItem = false;
                return;
            }
        }
        unlock.IsItem = toItem;
    }

    private void AddTraderUnlock()
    {
        List<PickRow> traders = PickNamed("Pick a trader", _snapshot.Traders);
        if (traders.Count == 0)
        {
            return;
        }

        string trader = traders[0].Id;
        List<PickRow> rows = new List<PickRow>();
        foreach (TraderOfferEntry entry in _snapshot.TraderOffers)
        {
            if (entry.Trader == trader)
            {
                rows.Add(
                    new PickRow
                    {
                        Id = entry.Id,
                        Name = _snapshot.ItemName(entry.Tpl),
                        Note = entry.Price,
                    }
                );
            }
        }

        if (rows.Count == 0)
        {
            Ui.Warn("No offers known for this trader. Start the server once, then try again.");
            return;
        }

        foreach (PickRow row in Pick("Pick what " + traders[0].Name + " sells after buying this card", rows))
        {
            _offer.TraderUnlocks.Add(new TraderUnlockLine { Trader = trader, Id = row.Id });
        }
        _offer.Countable = false;
        RewardsChanged();
        CardChanged?.Invoke();
    }
}
