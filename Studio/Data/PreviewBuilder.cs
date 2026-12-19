using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public partial class PreviewBuilder
{
    private const int FirstAddonOrder = 100;
    private const string ExchangeLabel = "expansionstore:exchange";

    private readonly TabProject _project;
    private readonly Snapshot _snapshot;
    private readonly List<JsonObject> _menu = new List<JsonObject>();
    private readonly Dictionary<string, JsonObject> _pages;
    private readonly Dictionary<string, JsonObject> _offers;
    private readonly Dictionary<string, JsonObject> _prices;
    private readonly JsonObject _english;
    private readonly HashSet<string> _ownTabs = new HashSet<string>();

    private readonly JsonObject? _itemGrids;

    public PreviewBuilder(StorePage store, TabProject project, Snapshot snapshot, JsonObject? itemGrids = null)
    {
        _project = project;
        _itemGrids = itemGrids;
        _snapshot = snapshot;
        JsonObject own = ProjectFiles.Build(project).Content;

        HashSet<string> installed = OwnInstalledCards();
        _pages = new Dictionary<string, JsonObject>();
        foreach (KeyValuePair<string, JsonObject> page in ProjectFiles.IndexById(store.Content["pages"] as JsonArray))
        {
            _pages[page.Key] = WithoutCards(page.Value, installed);
        }
        _offers = ProjectFiles.IndexById(store.Content["offers"] as JsonArray);
        _prices = ProjectFiles.IndexById(store.Content["prices"] as JsonArray);
        _english = store.Content["locale"]?["en"]?.DeepClone() as JsonObject ?? new JsonObject();

        AddTo(_pages, own["pages"] as JsonArray);
        AddTo(_offers, own["offers"] as JsonArray);
        AddTo(_prices, own["prices"] as JsonArray);
        foreach (KeyValuePair<string, JsonNode?> text in own["locale"]?["en"] as JsonObject ?? new JsonObject())
        {
            _english[text.Key] = text.Value?.DeepClone();
        }

        AddMenu(store.Content["menu"] as JsonArray, false);
        AddMenu(own["menu"] as JsonArray, true);
    }

    private HashSet<string> OwnInstalledCards()
    {
        HashSet<string> cards = new HashSet<string>();
        foreach (OfferEntry offer in _snapshot.Offers)
        {
            if (_project.Id.Length > 0 && offer.AddonId == _project.Id)
            {
                cards.Add(offer.Id);
            }
        }

        return cards;
    }

    private static JsonObject WithoutCards(JsonObject page, HashSet<string> cards)
    {
        JsonArray kept = new JsonArray();
        JsonArray all = page["blocks"] as JsonArray ?? new JsonArray();
        foreach (JsonNode? block in all)
        {
            if (!cards.Contains(ItemTrees.Text(block, "offerId")))
            {
                kept.Add(block?.DeepClone());
            }
        }
        if (kept.Count == all.Count)
        {
            return page;
        }

        JsonObject result = (JsonObject)page.DeepClone();
        result["blocks"] = kept;
        CloseEmptyRows(kept);
        return result;
    }

    private static void CloseEmptyRows(JsonArray blocks)
    {
        HashSet<int> used = new HashSet<int>();
        foreach (PreviewBlock block in ReadBlocks(blocks, -1))
        {
            for (int row = block.Y; row < block.Y + block.Rows; row++)
            {
                used.Add(row);
            }
        }

        foreach (PreviewBlock block in ReadBlocks(blocks, -1))
        {
            int empty = 0;
            for (int row = 0; row < block.Y; row++)
            {
                empty += used.Contains(row) ? 0 : 1;
            }
            if (empty > 0 && block.Raw["position"] is JsonObject position)
            {
                position["y"] = block.Y - empty;
            }
        }
    }

    private static void AddTo(Dictionary<string, JsonObject> into, JsonArray? list)
    {
        foreach (KeyValuePair<string, JsonObject> entry in ProjectFiles.IndexById(list))
        {
            into[entry.Key] = entry.Value;
        }
    }

    private void AddMenu(JsonArray? list, bool own)
    {
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is not JsonObject entry)
            {
                continue;
            }

            if (!own && _project.Id.Length > 0 && _snapshot.FindTab(ItemTrees.Text(entry, "id"))?.AddonId == _project.Id)
            {
                continue;
            }

            if (own)
            {
                _ownTabs.Add(ItemTrees.Text(entry, "id"));
            }

            int at = _menu.Count;
            int order = OrderOf(entry);
            while (at > 0 && OrderOf(_menu[at - 1]) > order)
            {
                at--;
            }
            _menu.Insert(at, entry);
        }
    }

    private int OrderOf(JsonObject entry)
    {
        int order = ProjectFiles.Number(entry, "order", 0);
        bool own = _ownTabs.Contains(ItemTrees.Text(entry, "id"));
        bool underOwn = _ownTabs.Contains(ItemTrees.Text(entry, "parentId"));
        return own && !underOwn ? Math.Max(FirstAddonOrder, order) : order;
    }

    private JsonObject? FindTab(string id)
    {
        foreach (JsonObject entry in _menu)
        {
            if (ItemTrees.Text(entry, "id") == id)
            {
                return entry;
            }
        }

        return null;
    }

    private List<JsonObject> ChildrenOf(string id)
    {
        List<JsonObject> children = new List<JsonObject>();
        foreach (JsonObject entry in _menu)
        {
            if (ItemTrees.Text(entry, "parentId") == id)
            {
                children.Add(entry);
            }
        }

        return children;
    }

    public string TabTitle(string id)
    {
        JsonObject? tab = FindTab(id);
        string title = TabName(id, tab);
        string parentId = ItemTrees.Text(tab, "parentId");
        string parent = parentId.Length == 0 ? "" : TabName(parentId, FindTab(parentId));
        if (parent.Length > 0 && parent != title)
        {
            return title.Length > 0 ? parent + " / " + title : parent;
        }
        return title.Length > 0 ? title : "Store tab";
    }

    private string TabName(string id, JsonObject? tab)
    {
        string title = _snapshot.FindTab(id)?.Name ?? "";
        if (title.Length == 0 || title == id)
        {
            title = ItemTrees.Text(_english, ItemTrees.Text(tab, "nameKey"));
        }
        return title == id ? "" : title;
    }

    public string PageToShow(string tabId)
    {
        tabId = _snapshot.PlacementPage(tabId);
        JsonObject? tab = FindTab(tabId);
        if (tab == null || ItemTrees.Text(tab, "pageId").Length > 0)
        {
            return tabId;
        }

        List<JsonObject> children = ChildrenOf(tabId);
        return children.Count > 0 ? ItemTrees.Text(children[0], "id") : tabId;
    }

    public List<PreviewBlock> BlocksOf(string tabId)
    {
        JsonObject? tab = FindTab(tabId);
        string pageId = ItemTrees.Text(tab, "pageId");
        List<PreviewBlock> blocks = new List<PreviewBlock>();
        if (pageId.Length == 0 || !_pages.TryGetValue(pageId, out JsonObject? page))
        {
            return blocks;
        }

        int ownIndex = IndexOfTab(tabId);
        List<PreviewBlock> storeBlocks = ReadBlocks(page["blocks"] as JsonArray, ownIndex);
        if (ownIndex >= 0)
        {
            return storeBlocks;
        }

        for (int i = 0; i < _project.Tabs.Count; i++)
        {
            if (_snapshot.PlacementPage(_project.Tabs[i].TargetTabId ?? "") == tabId && _project.Tabs[i].AtTop)
            {
                AddBelow(blocks, PlacementBlocks(i));
            }
        }
        AddBelow(blocks, storeBlocks);
        for (int i = 0; i < _project.Tabs.Count; i++)
        {
            if (_snapshot.PlacementPage(_project.Tabs[i].TargetTabId ?? "") == tabId && !_project.Tabs[i].AtTop)
            {
                AddBelow(blocks, PlacementBlocks(i));
            }
        }

        return blocks;
    }

    private int IndexOfTab(string tabId)
    {
        for (int i = 0; i < _project.Tabs.Count; i++)
        {
            if (!_project.Tabs[i].IsPlacement && _project.Tabs[i].Id == tabId)
            {
                return i;
            }
        }

        return -1;
    }

    private List<PreviewBlock> PlacementBlocks(int index)
    {
        JsonArray raw = new JsonArray();
        foreach (OfferModel offer in _project.Tabs[index].Offers)
        {
            raw.Add(ProjectFiles.BuildBlock(offer));
        }

        return ReadBlocks(raw, index);
    }

    private static List<PreviewBlock> ReadBlocks(JsonArray? list, int tabIndex)
    {
        List<PreviewBlock> blocks = new List<PreviewBlock>();
        int number = 0;
        foreach (JsonNode? node in list ?? new JsonArray())
        {
            if (node is JsonObject raw)
            {
                CardShape shape = CardShape.Find(ItemTrees.Text(raw, "aspectRatio"));
                PreviewBlock block = new PreviewBlock();
                block.Raw = raw;
                block.Key = tabIndex >= 0 ? tabIndex + ":" + number : "";
                block.X = ProjectFiles.Number(raw["position"] as JsonObject, "x", 0);
                block.Y = ProjectFiles.Number(raw["position"] as JsonObject, "y", 0);
                block.Columns = shape.Columns;
                block.Rows = shape.Rows;
                blocks.Add(block);
            }
            number++;
        }

        return blocks;
    }

    private static void AddBelow(List<PreviewBlock> into, List<PreviewBlock> blocks)
    {
        int start = RowsOf(into);
        foreach (PreviewBlock block in blocks)
        {
            block.Y += start;
            into.Add(block);
        }
    }

    public static int RowsOf(List<PreviewBlock> blocks)
    {
        int rows = 0;
        foreach (PreviewBlock block in blocks)
        {
            rows = Math.Max(rows, block.Y + block.Rows);
        }

        return rows;
    }

    public JsonObject Build(string tabId, bool marks, string selectedKey, string productOfferId)
    {
        JsonObject state = new JsonObject();
        state["type"] = "state";
        state["marks"] = marks;
        state["selected"] = selectedKey;

        JsonObject? tab = FindTab(tabId);
        string parentId = ItemTrees.Text(tab, "parentId");
        JsonObject? root = parentId.Length > 0 ? FindTab(parentId) ?? tab : tab;
        string rootId = ItemTrees.Text(root, "id");
        state["tab"] = tabId;
        state["root"] = rootId;
        state["title"] = Name(tab, "nameKey");
        state["parent"] = parentId.Length > 0 ? Name(root, "nameKey") : "";
        string background = ItemTrees.Text(tab, "backgroundUrl");
        state["background"] = background.Length > 0 ? background : ItemTrees.Text(root, "backgroundUrl");
        state["roots"] = MenuOf("", tabId, rootId, marks);
        state["children"] = MenuOf(rootId, tabId, rootId, marks);
        bool exchange = HasLabel(tab, ExchangeLabel);
        state["exchange"] = exchange;
        state["ownPage"] = exchange;
        state["tokens"] = tabId == Snapshot.TokensTabId;
        state["hasPage"] = ItemTrees.Text(tab, "pageId").Length > 0;
        bool ownTab = _ownTabs.Contains(tabId);
        state["ownTab"] = ownTab;

        List<PreviewBlock> blocks = BlocksOf(tabId);
        JsonArray cards = new JsonArray();
        foreach (PreviewBlock block in blocks)
        {
            JsonObject card = Card(block);
            if (tabId == Snapshot.TokensTabId)
            {
                AddTokenPreview(card);
            }
            cards.Add(card);
        }
        state["blocks"] = cards;
        state["rows"] = RowsOf(blocks);
        state["groups"] = Groups(tabId, blocks);
        state["product"] = productOfferId.Length > 0 ? Product(productOfferId, tabId, blocks) : null;
        return state;
    }

    private JsonArray Groups(string tabId, List<PreviewBlock> blocks)
    {
        JsonArray groups = new JsonArray();
        for (int i = 0; i < _project.Tabs.Count; i++)
        {
            TabModel tab = _project.Tabs[i];
            if (tab.IsPlacement ? _snapshot.PlacementPage(tab.TargetTabId ?? "") != tabId : tab.Id != tabId)
            {
                continue;
            }

            int top = 0;
            int bottom = 0;
            bool found = false;
            foreach (PreviewBlock block in blocks)
            {
                if (block.Key.StartsWith(i + ":", StringComparison.Ordinal))
                {
                    OfferModel offer = tab.Offers[int.Parse(block.Key.Substring(block.Key.IndexOf(':') + 1))];
                    top = block.Y - offer.Y;
                    bottom = Math.Max(bottom, block.Y + block.Rows);
                    found = true;
                }
            }

            JsonObject group = new JsonObject();
            group["tab"] = i;
            group["top"] = top;
            group["rows"] = found ? bottom - top : 0;
            group["open"] = !tab.IsPlacement;
            groups.Add(group);
        }

        return groups;
    }

    private bool IsHiddenInGame(string tabId)
    {
        if (_snapshot.FindTab(tabId)?.HiddenUntilFilled != true)
        {
            return false;
        }

        foreach (JsonObject child in ChildrenOf(tabId))
        {
            if (!IsHiddenInGame(ItemTrees.Text(child, "id")))
            {
                return false;
            }
        }

        return BlocksOf(tabId).Count == 0;
    }

    private JsonArray MenuOf(string parentId, string selectedId, string rootId, bool marks)
    {
        JsonArray list = new JsonArray();
        foreach (JsonObject entry in _menu)
        {
            if (ItemTrees.Text(entry, "parentId") != parentId)
            {
                continue;
            }

            string id = ItemTrees.Text(entry, "id");
            bool active = id == selectedId || (parentId.Length == 0 && id == rootId);
            if (IsHiddenInGame(id))
            {
                continue;
            }

            string icon = ItemTrees.Text(entry, "iconUrl");
            string selectedIcon = ItemTrees.Text(entry, "selectedIconUrl");
            bool own = _ownTabs.Contains(id);

            JsonObject item = new JsonObject();
            item["id"] = id;
            item["name"] = Name(entry, "nameKey");
            item["icon"] = active && selectedIcon.Length > 0 ? selectedIcon : icon;
            item["active"] = active;
            item["labels"] = entry["labels"]?.DeepClone() ?? new JsonArray();
            item["own"] = own;
            item["takesCards"] = own ? ItemTrees.Text(entry, "pageId").Length > 0 : _snapshot.FindTab(id)?.OpenForCards == true;
            list.Add(item);
        }

        return list;
    }

    private static bool HasLabel(JsonObject? tab, string label)
    {
        foreach (JsonNode? entry in tab?["labels"] as JsonArray ?? new JsonArray())
        {
            if (entry?.ToString() == label)
            {
                return true;
            }
        }

        return false;
    }

    private string Name(JsonObject? entry, string keyName)
    {
        return entry == null ? "" : ProjectFiles.Localised(_english, entry, keyName);
    }
}
