using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private void DropTab(TabModel moving, TabModel target, DropSpot spot)
    {
        if (spot == DropSpot.Into)
        {
            moving.ParentId = target.Id;
            moving.Order = 1000;
        }
        else
        {
            moving.ParentId = target.ParentId;
            _project.MoveTab(moving, target, spot == DropSpot.After);
        }

        _tab = moving;
        _offer = null;
        _browsing = "";
        Rebuild();
        Status.Text = spot == DropSpot.Into ? moving.Name + " is now a sub-tab of " + target.Name : "Moved " + moving.Name;
    }

    private void DropCard(TabModel from, OfferModel offer, TabModel to, OfferModel? target, DropSpot spot)
    {
        if (target != null)
        {
            from.MoveNextTo(offer, target, spot == DropSpot.After);
            _offer = offer;
            Rebuild();
            Status.Text = "Moved " + offer.Shown.Name;
            return;
        }

        SendCardTo(from, offer, to);
    }

    private void SendCardTo(TabModel from, OfferModel offer, TabModel to)
    {
        foreach (OfferModel there in to.Offers)
        {
            if (there.Id == offer.Id)
            {
                Status.Text = offer.Shown.Name + " is already in " + to.ShownName(_snapshot) + ".";
                ShowPage();
                return;
            }
        }

        OfferModel moved = offer;
        if (to.IsPlacement && !from.IsPlacement)
        {
            moved = OfferTools.MakeLink(offer.Shown);
        }
        else
        {
            from.Offers.Remove(offer);
        }
        to.PlaceInFirstGap(moved);
        to.Offers.Add(moved);
        _tab = to;
        _offer = moved;
        _browsing = "";
        _product = "";
        Rebuild();
        Status.Text = moved.Linked
            ? moved.Shown.Name + " now also shows in the store's " + to.ShownName(_snapshot)
            : "Moved " + moved.Shown.Name + " to " + to.ShownName(_snapshot);
    }

    private TabModel? PlacementOn(string storeTabId)
    {
        foreach (TabModel tab in _project.Tabs)
        {
            if (
                tab.TargetTabId != null
                && (_snapshot?.PlacementPage(tab.TargetTabId) ?? tab.TargetTabId) == (_snapshot?.PlacementPage(storeTabId) ?? storeTabId)
            )
            {
                return tab;
            }
        }

        return null;
    }

    private TabModel FindPlacement(string storeTabId)
    {
        return PlacementOn(storeTabId) ?? _project.PlacementIn(storeTabId, true);
    }

    private TabModel? TabForNewCard()
    {
        if (!NeedSnapshot())
        {
            return null;
        }

        if (_browsing.Length > 0)
        {
            if (_snapshot!.FindTab(_browsing)?.OpenForCards == true)
            {
                return FindPlacement(_browsing);
            }
            Ui.Warn("Add-ons can't put cards in this store tab. Pick one of your own tabs on the left, or another store tab.");
            return null;
        }

        if (_tab == null || (!_tab.IsPlacement && _tab.PageId == null))
        {
            Ui.Warn("Pick a tab that has its own page first.");
            return null;
        }

        return _tab;
    }

    private void AddCard(bool group)
    {
        if (ShownTabId == Snapshot.TokensTabId)
        {
            if (!group)
            {
                AddTokenOffer();
            }
            return;
        }
        TabModel? tab = TabForNewCard();
        if (tab == null)
        {
            return;
        }

        OfferModel offer = new OfferModel();
        offer.Name = group ? "New group" : "New card";
        if (group)
        {
            offer.IsGroup = true;
            offer.PartsEdited = true;
            offer.Ratio = "1:2";
        }
        tab.PlaceInFirstGap(offer);
        tab.Offers.Add(offer);
        GoTo(tab, offer);
        _page = group ? "Gives" : "Look";
        Rebuild();
        Status.Text = group ? "New group card. Add cards or items to it." : "New card. Set the name and price, then open 'Gives'.";
    }

    private bool _pickHideoutSet;

    private void OnAddHideoutSet()
    {
        TabModel? tab = TabForNewCard();
        if (tab == null)
        {
            return;
        }

        OfferModel offer = new OfferModel();
        offer.Name = "New hideout set";
        offer.IsGroup = true;
        offer.PartsEdited = true;
        offer.Ratio = "1:4";
        offer.Countable = false;
        tab.PlaceInFirstGap(offer);
        tab.Offers.Add(offer);
        GoTo(tab, offer);
        _page = "Gives";
        _pickHideoutSet = true;
        Rebuild();
        Status.Text = "New hideout set. Add screenshots under Look > More pictures.";
    }

    private void OnAddUpgradeKit()
    {
        if (NeedSnapshot())
        {
            AddKits("Pick a hideout upgrade", _snapshot!.UpgradeKits);
        }
    }

    private void OnAddCraftKit()
    {
        if (NeedSnapshot())
        {
            AddKits("Pick a craft", _snapshot!.CraftKits);
        }
    }

    private void AddKits(string title, List<KitEntry> kits)
    {
        if (kits.Count == 0)
        {
            Ui.Warn("The store data has no hideout kits. Update the Expansion Store and start the SPT server once.");
            return;
        }

        TabModel? tab = TabForNewCard();
        if (tab == null)
        {
            return;
        }

        List<PickRow> rows = new List<PickRow>();
        foreach (KitEntry kit in kits)
        {
            rows.Add(
                new PickRow
                {
                    Id = kit.Id,
                    Name = kit.Name,
                    Group = kit.AreaName,
                    Note = kit.Items.Count + " kinds of items",
                    Tag = kit,
                }
            );
        }

        ListPicker picker = new ListPicker(title, rows);
        picker.Owner = DesignWindow;
        if (picker.ShowDialog() != true || picker.Picked.Count == 0)
        {
            if (tab.IsPlacement && tab.Offers.Count == 0 && tab != _tab)
            {
                _project.Tabs.Remove(tab);
            }
            return;
        }

        OfferModel? last = null;
        foreach (PickRow row in picker.Picked)
        {
            last = OfferTools.MakeKit((KitEntry)row.Tag!);
            tab.PlaceInFirstGap(last);
            tab.Offers.Add(last);
        }

        GoTo(tab, last);
        _page = "Look";
        Rebuild();
        Status.Text = picker.Picked.Count == 1 ? "Added " + last!.Name : "Added " + picker.Picked.Count + " kits";
    }

    private void OnAddOutfit()
    {
        TabModel? tab = TabForNewCard();
        if (tab == null)
        {
            return;
        }

        OutfitWindow window = new OutfitWindow(_snapshot!, new StoreArt(_install!), _project, tab);
        window.Owner = DesignWindow;
        if (window.ShowDialog() != true)
        {
            if (tab.IsPlacement && tab.Offers.Count == 0 && tab != _tab)
            {
                _project.Tabs.Remove(tab);
            }
            return;
        }

        AddOutfit(tab, window.Set);
    }

    public void AddOutfit(TabModel tab, OutfitSet set)
    {
        GoTo(tab, set.AddTo(_project, tab, _snapshot!));
        Rebuild();
        Status.Text = "Added " + set.Name;
    }

    private void AddTab(string? parentId)
    {
        TabModel tab = new TabModel();
        tab.ParentId = parentId;
        tab.Order = 100;
        foreach (TabModel other in _project.Tabs)
        {
            tab.Order = Math.Max(tab.Order, other.IsPlacement ? 0 : other.Order + 1);
        }
        _project.Tabs.Add(tab);
        GoTo(tab, null);
        Rebuild();
    }

    private void OnAddToStore()
    {
        if (!NeedSnapshot())
        {
            return;
        }

        StorePlaceWindow window = new StorePlaceWindow(_snapshot!, _install!, _project);
        window.Owner = DesignWindow;
        if (window.ShowDialog() != true || window.Target == null)
        {
            return;
        }

        if (window.AsSubTab)
        {
            AddTab(window.Target.Id);
            Status.Text = "Your new sub-tab in " + window.Target.Name + ". Set a name and an icon.";
            return;
        }

        AddToStore(window.Target.Id, window.AtTop, window.Cards);
    }

    public void AddToStore(string storeTabId, bool atTop, List<OfferModel> cards)
    {
        TabModel placement = _project.PlacementIn(storeTabId, atTop);
        foreach (OfferModel card in cards)
        {
            if (
                !placement.Offers.Exists(
                    delegate(OfferModel there)
                    {
                        return there.Id == card.Id;
                    }
                )
            )
            {
                OfferModel link = OfferTools.MakeLink(card);
                placement.PlaceInFirstGap(link);
                placement.Offers.Add(link);
            }
        }

        GoTo(placement, null);
        Rebuild();
        Status.Text = "Your cards in " + placement.ShownName(_snapshot);
    }

    private void CopyTab(TabModel tab)
    {
        TabModel copy = OfferTools.CopyTab(tab);
        _project.Tabs.Add(copy);
        _project.MoveTab(copy, tab, true);
        _tab = copy;
        _offer = null;
        _browsing = "";
        Rebuild();
        Status.Text = "Duplicated " + tab.Name + " with " + copy.Offers.Count + (copy.Offers.Count == 1 ? " card" : " cards");
    }

    private void DeleteTab(TabModel tab)
    {
        List<TabModel> removing = new List<TabModel>();
        removing.Add(tab);
        int cards = tab.Offers.Count;
        foreach (TabModel other in _project.Tabs)
        {
            if (!tab.IsPlacement && other.ParentId == tab.Id)
            {
                removing.Add(other);
                cards += other.Offers.Count;
            }
        }

        if (
            cards > 0
            && !Ui.Ask(
                "Delete '"
                    + tab.ShownName(_snapshot)
                    + "'"
                    + (removing.Count > 1 ? " and its " + (removing.Count - 1) + " sub-tab(s)" : "")
                    + ", with "
                    + cards
                    + (cards == 1 ? " card?" : " cards?")
                    + (tab.IsPlacement ? "\n\nThe store's own tab stays." : "")
            )
        )
        {
            return;
        }

        foreach (TabModel entry in removing)
        {
            foreach (OfferModel offer in entry.Offers.ToArray())
            {
                OfferTools.RemoveOffer(_project, entry, offer);
            }
            _project.Tabs.Remove(entry);
        }

        GoTo(FirstTab(), null);
        Rebuild();
        Status.Text = "Deleted. Undo brings it back.";
    }

    private void CopyCard(TabModel tab, OfferModel offer)
    {
        OfferModel copy = OfferTools.Copy(offer);
        copy.Name = offer.Name + " (copy)";
        tab.PlaceInFirstGap(copy);
        tab.Offers.Add(copy);
        _tab = tab;
        _offer = copy;
        _browsing = "";
        _product = "";
        Rebuild();
    }

    private void DeleteCard(TabModel tab, OfferModel offer)
    {
        int links = 0;
        foreach (TabModel other in _project.Tabs)
        {
            foreach (OfferModel card in other.Offers)
            {
                links += card.Source == offer ? 1 : 0;
            }
        }
        if (links > 0 && !Ui.Ask("'" + offer.Name + "' also shows in " + links + " other place(s). Delete it everywhere?"))
        {
            return;
        }

        OfferTools.RemoveOffer(_project, tab, offer);
        _offer = null;
        _product = "";
        Rebuild();
        Status.Text = "Deleted " + offer.Shown.Name + ". Undo brings it back.";
    }
}
