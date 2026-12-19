using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private JsonObject? _itemGrids;
    private string _browsingTitle = "Store tab";

    private string ShownTabId
    {
        get
        {
            if (_browsing.Length > 0)
            {
                return _browsing;
            }

            string id = _tab?.TargetTabId ?? _tab?.Id ?? "";
            return _snapshot?.PlacementPage(id) ?? id;
        }
    }

    public PreviewBuilder? MakePreview()
    {
        return _storePage == null || _snapshot == null ? null : new PreviewBuilder(_storePage, _project, _snapshot, _itemGrids);
    }

    private void ShowPage()
    {
        PreviewBuilder? builder = MakePreview();
        bool tokens = ShownTabId == Snapshot.TokensTabId;
        if (_addCardButton != null && _moreCardTypes != null)
        {
            _addCardButton.Content = tokens ? "+ Token offer" : "+ Card";
            _addCardButton.ToolTip = tokens ? "Sell a token registered by a mod" : "Add a card";
            _moreCardTypes.Visibility = tokens ? Visibility.Collapsed : Visibility.Visible;
        }
        FullscreenButton.IsEnabled = builder != null && ShownTabId.Length > 0;
        if (_fullscreen && builder != null)
        {
            JsonObject page = builder.Build(_previewTab, false, "", _previewProduct);
            page["fullscreen"] = true;
            _preview.ShowPage(page, ProjectFiles.AllImages(_project));
            return;
        }
        ProductButton.IsEnabled = _offer != null || _product.Length > 0;
        ProductButton.Content = _product.Length > 0 ? "Back" : "Product page";
        ProductButton.Tag = _product.Length > 0 ? "\uE72B" : "\uE7B8";
        ProductButton.ToolTip = _product.Length > 0 ? "Back to the store" : "Product page (double-click a card to preview it)";
        if (builder == null || ShownTabId.Length == 0)
        {
            return;
        }

        string key = "";
        if (_tab != null && _offer != null && _browsing.Length == 0)
        {
            key = _project.Tabs.IndexOf(_tab) + ":" + _tab.Offers.IndexOf(_offer);
        }
        JsonObject state = builder.Build(ShownTabId, MarksBox.IsChecked == true, key, _product);
        state["shortcuts"] = System.Text.Json.JsonSerializer.SerializeToNode(PreviewShortcuts());
        _preview.ShowPage(state, ProjectFiles.AllImages(_project));
    }

    private void OnPreviewMessage(JsonObject message)
    {
        if (!Root.IsVisible)
        {
            return;
        }
        string type = ItemTrees.Text(message, "type");
        if (type == "fullscreen")
        {
            SetFullscreen(!_fullscreen);
            return;
        }
        if (_fullscreen)
        {
            BrowseFullscreen(type, message);
            return;
        }
        if (type == "tab")
        {
            Browse(ItemTrees.Text(message, "tab"));
        }
        else if (type == "card")
        {
            FindCard(ItemTrees.Text(message, "key"), out TabModel? tab, out OfferModel? offer);
            if (tab != null && offer != null && offer != _offer)
            {
                Select(tab, offer);
            }
        }
        else if (type == "storeCard")
        {
            Status.Text = "The store's own cards can't be changed.";
        }
        else if (type == "product")
        {
            ShowProduct(ItemTrees.Text(message, "offer"));
        }
        else if (type == "back")
        {
            _product = "";
            ShowPage();
        }
        else if (type == "add")
        {
            AddCard(false);
        }
        else if (type == "refresh")
        {
            ShowPage();
        }
        else if (type == "key")
        {
            OnPreviewKey(ItemTrees.Text(message, "key"));
        }
        else if (type == "cell" || type == "next" || type == "toTab")
        {
            OnPreviewDrop(type, message);
        }
    }

    private void ShowProduct(string offerId)
    {
        OfferModel? here = _tab?.Offers.Find(card => card.Id == offerId);
        OfferModel? own = here ?? _project.FindOffer(offerId);
        TabModel? home = here != null || own == null ? _tab : _project.FindTabOf(own);
        if (own != null && home != null)
        {
            GoTo(home, own);
        }
        _product = offerId;
        ShowAll();
    }

    private void FindCard(string key, out TabModel? tab, out OfferModel? offer)
    {
        tab = null;
        offer = null;
        string[] parts = key.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int tabIndex) || !int.TryParse(parts[1], out int offerIndex))
        {
            return;
        }

        if (tabIndex >= 0 && tabIndex < _project.Tabs.Count && offerIndex >= 0 && offerIndex < _project.Tabs[tabIndex].Offers.Count)
        {
            tab = _project.Tabs[tabIndex];
            offer = tab.Offers[offerIndex];
        }
    }

    private void Browse(string tabId)
    {
        PreviewBuilder? builder = MakePreview();
        if (builder == null)
        {
            return;
        }

        TabModel? own = _project.FindTab(tabId);
        string shown = own != null ? tabId : builder.PageToShow(tabId);
        own ??= _project.FindTab(shown) ?? PlacementOn(shown);
        if (own != null)
        {
            Select(own, null);
            return;
        }

        _tab = null;
        _offer = null;
        _product = "";
        _details = false;
        _browsing = shown;
        _browsingTitle = builder.TabTitle(shown);
        ShowAll();
    }

    private void OnPreviewDrop(string type, JsonObject message)
    {
        FindCard(ItemTrees.Text(message, "key"), out TabModel? tab, out OfferModel? offer);
        if (tab == null || offer == null)
        {
            ShowPage();
            return;
        }

        if (type == "toTab")
        {
            string targetId = ItemTrees.Text(message, "tab");
            TabModel? own = _project.FindTab(targetId);
            if (own != null && own.PageId != null)
            {
                SendCardTo(tab, offer, own);
            }
            else if (_snapshot?.FindTab(targetId)?.OpenForCards == true)
            {
                SendCardTo(tab, offer, FindPlacement(targetId));
            }
            else
            {
                ShowPage();
            }
            return;
        }

        if (type == "next")
        {
            FindCard(ItemTrees.Text(message, "target"), out TabModel? targetTab, out OfferModel? target);
            bool after = ProjectFiles.Flag(message, "after");
            if (target == null || targetTab == null)
            {
                ShowPage();
                return;
            }
            if (targetTab != tab)
            {
                tab.Offers.Remove(offer);
                targetTab.Offers.Add(offer);
            }
            targetTab.MoveNextTo(offer, target, after);
            tab = targetTab;
        }
        else
        {
            int x = ProjectFiles.Number(message, "x", 0);
            int y = ProjectFiles.Number(message, "y", 0);
            if (!tab.IsFree(offer, x, y))
            {
                Status.Text = "No room for that card there.";
                ShowPage();
                return;
            }
            offer.X = x;
            offer.Y = y;
        }

        _tab = tab;
        _offer = offer;
        _browsing = "";
        Rebuild();
        Status.Text = "Moved " + offer.Shown.Name;
    }

    private void OnPreviewKey(string key)
    {
        if (key == "delete" && _tab != null && _offer != null)
        {
            DeleteCard(_tab, _offer);
        }
        else
        {
            foreach ((string name, KeyGesture _) in Commands)
            {
                if (name == key)
                {
                    KeyGesture gesture = Shortcut(name);
                    RunShortcut(gesture.Key, gesture.Modifiers, new RoutedEventArgs());
                    break;
                }
            }
        }
    }
}
