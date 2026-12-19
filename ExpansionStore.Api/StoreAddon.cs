using SPTarkov.Server.Core.Models.Enums.Hideout;

namespace ExpansionStore.Api;

public class StoreAddon
{
    private readonly HashSet<string> _tabIds = new HashSet<string>();
    private readonly HashSet<string> _cardIds = new HashSet<string>();

    public StoreAddon(string id, string name, string author, string version)
    {
        Id = id ?? "";
        Name = name ?? "";
        Author = author ?? "";
        Version = version ?? "";

        if (Id.Length == 0)
        {
            AddProblem("the add-on has no id");
        }
        foreach (char letter in Id)
        {
            bool allowed = (letter >= 'a' && letter <= 'z') || (letter >= '0' && letter <= '9') || letter == '-';
            if (!allowed)
            {
                AddProblem("the id '" + Id + "' can only have a-z, 0-9 and dashes");
                break;
            }
        }
    }

    public string Id { get; }

    public string Name { get; }

    public string Author { get; }

    public string Version { get; }

    public string Description { get; set; } = "";

    public List<StoreTab> Tabs { get; } = new List<StoreTab>();

    public List<StoreSection> Placements { get; } = new List<StoreSection>();

    public List<string> Problems { get; } = new List<string>();

    public StoreTab AddTab(string id, string name)
    {
        return AddTab(id, name, "");
    }

    public StoreTab AddSubTab(string parentTabId, string id, string name)
    {
        return AddTab(id, name, parentTabId);
    }

    public StoreSection AddToStoreTab(string storeTabId, StorePosition position)
    {
        StoreSection section = new StoreSection(this, storeTabId, position);
        Placements.Add(section);
        return section;
    }

    internal StoreTab AddTab(string id, string name, string parentTabId)
    {
        if (string.IsNullOrWhiteSpace(id) || !_tabIds.Add(id))
        {
            AddProblem("tab id '" + id + "' is empty or used twice");
        }

        StoreTab tab = new StoreTab(this, id, name, parentTabId);
        Tabs.Add(tab);
        return tab;
    }

    internal StoreCard MakeCard(string id, string name, int price)
    {
        if (string.IsNullOrWhiteSpace(id) || !_cardIds.Add(id))
        {
            AddProblem("card id '" + id + "' is empty or used twice");
        }

        return new StoreCard(this, id, name, price);
    }

    internal bool HasCard(string id)
    {
        return _cardIds.Contains(id);
    }

    internal List<string> CardIds()
    {
        return new List<string>(_cardIds);
    }

    internal void AddProblem(string problem)
    {
        Problems.Add(problem);
    }
}

public class StoreSection
{
    private readonly StoreAddon _addon;

    internal StoreSection(StoreAddon addon, string storeTabId, StorePosition position)
    {
        _addon = addon;
        TabId = storeTabId;
        Position = position;
    }

    public string TabId { get; }

    public StorePosition Position { get; }

    public List<StoreCard> Cards { get; } = new List<StoreCard>();

    protected StoreAddon Addon
    {
        get { return _addon; }
    }

    public StoreCard AddCard(string id, string name, int price)
    {
        StoreCard card = _addon.MakeCard(id, name, price);
        Cards.Add(card);
        return card;
    }

    public void ShowCard(StoreCard card)
    {
        if (!Cards.Contains(card))
        {
            Cards.Add(card);
        }
    }

    public StoreCard AddPresetCard(string presetId, int price, string name = "")
    {
        StoreCard card = AddCard(presetId, name, price);
        card.AddWeaponPreset(presetId);
        card.Size = CardSize.Wide;
        return card;
    }

    public StoreCard AddClothingCard(string customizationId, int price, string name = "")
    {
        StoreCard card = AddCard(customizationId, name, price);
        card.AddCustomization(customizationId);
        card.BuyOnce = true;
        return card;
    }

    public StoreCard AddHideoutSetCard(string id, string name, int price, List<string> styleIds)
    {
        StoreCard card = AddCard(id, name, price);
        foreach (string styleId in styleIds)
        {
            card.AddCustomization(styleId);
        }
        card.BuyOnce = true;
        card.Size = CardSize.Banner;
        return card;
    }

    public StoreCard AddUpgradeKitCard(HideoutAreas area, int level, int price, string name = "")
    {
        StoreCard card = AddCard("upgrade-kit-" + (int)area + "-" + level, name, price);
        card.AddUpgradeKit(area, level);
        return card;
    }

    public StoreCard AddCraftKitCard(string recipeId, int price, string name = "")
    {
        StoreCard card = AddCard("craft-kit-" + recipeId, name, price);
        card.AddCraftKit(recipeId);
        return card;
    }

    public StoreCard AddTraderItemCard(string traderId, string itemId, int price, int count = 1, string name = "")
    {
        StoreCard card = AddCard(traderId + "-" + itemId + "-" + count, name, price);
        card.AddItem(itemId, count);
        card.RequireTrader(traderId, 1);
        return card;
    }
}

public class StoreTab : StoreSection
{
    internal StoreTab(StoreAddon addon, string id, string name, string parentTabId)
        : base(addon, StoreIds.Tab(addon.Id, id), StorePosition.Top)
    {
        Id = id;
        Name = name;
        ParentTabId = parentTabId;
    }

    public string Id { get; }

    public string Name { get; }

    public string ParentTabId { get; }

    public string Icon { get; set; } = "";

    public string SelectedIcon { get; set; } = "";

    public string Background { get; set; } = "";

    public Dictionary<string, string> Names { get; } = new Dictionary<string, string>();

    public StoreTab SetName(string language, string text)
    {
        Names[language] = text ?? "";
        return this;
    }

    public StoreTab AddSubTab(string id, string name)
    {
        return Addon.AddTab(id, name, TabId);
    }
}
