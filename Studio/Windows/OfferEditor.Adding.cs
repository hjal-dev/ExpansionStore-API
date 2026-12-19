using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private void AddFromBrowser(string title, string type, string mod = "")
    {
        List<LibraryEntry> picked = ItemBrowser.Ask(_owner, _snapshot, _install, title, type, mod, false);
        if (picked.Count > 0)
        {
            CardFiller.Add(_offer, picked, _snapshot);
            RewardsChanged();
        }
    }

    private void AddItems()
    {
        AddFromBrowser("Pick items", ItemLibrary.Items);
    }

    private void AddPresets()
    {
        AddFromBrowser("Pick weapons or gear", ItemLibrary.Presets);
    }

    private void AddBuilds()
    {
        if (_install.ReadBuilds().Count == 0)
        {
            Ui.Warn("You have no saved weapon or equipment builds.");
            return;
        }

        AddFromBrowser("Pick saved builds", "", LibraryEntry.Yours);
    }

    private void AddClothing()
    {
        AddFromBrowser("Pick clothing, voices or heads", ItemLibrary.Clothing);
    }

    private void AddStyles()
    {
        AddFromBrowser("Pick hideout styles", ItemLibrary.Hideout);
    }

    public void PickHideoutSet()
    {
        AddFromBrowser("Pick the styles for this set", ItemLibrary.Hideout);
    }

    private void AddToken()
    {
        foreach (PickRow row in PickNamed("Pick tokens", _snapshot.Tokens))
        {
            _offer.Tokens.TryAdd(row.Id, 1);
        }
        RewardsChanged();
    }

    private void AddGift()
    {
        List<PickRow> picked = PickNamed("Pick a gift code", _snapshot.Gifts);
        if (picked.Count > 0)
        {
            _offer.Gift = picked[0].Id;
            RewardsChanged();
        }
    }
}
