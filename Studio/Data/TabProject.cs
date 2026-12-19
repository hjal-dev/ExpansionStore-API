using System.Text.Json.Nodes;

namespace ExpansionStore.App.Data;

public class TabProject
{
    public string? Folder { get; set; }
    public string Id { get; set; } = "";
    public string Name { get; set; } = "My tab";
    public string Author { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Description { get; set; } = "";
    public string RequiresStoreVersion { get; set; } = "1.0.0";
    public List<TabModel> Tabs { get; set; } = new List<TabModel>();

    public JsonObject RawInfo { get; set; } = new JsonObject();
    public JsonObject RawContent { get; set; } = new JsonObject();
    public JsonObject RawGrants { get; set; } = new JsonObject();
    public HashSet<string> LoadedIds { get; set; } = new HashSet<string>();
    public HashSet<string> LoadedImages { get; set; } = new HashSet<string>();
    public HashSet<string> LoadedParts { get; set; } = new HashSet<string>();

    public OfferModel? FindOffer(string id)
    {
        foreach (TabModel tab in Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Id == id && !offer.Linked)
                {
                    return offer;
                }
            }
        }

        return null;
    }

    public TabModel? FindByKey(string key)
    {
        foreach (TabModel tab in Tabs)
        {
            if (tab.Key == key)
            {
                return tab;
            }
        }

        return null;
    }

    public TabModel PlacementIn(string storeTabId, bool atTop)
    {
        foreach (TabModel tab in Tabs)
        {
            if (tab.TargetTabId == storeTabId && tab.AtTop == atTop)
            {
                return tab;
            }
        }

        TabModel placement = new TabModel();
        placement.TargetTabId = storeTabId;
        placement.AtTop = atTop;
        Tabs.Add(placement);
        return placement;
    }

    public List<TabModel> SortedTabs()
    {
        List<TabModel> own = new List<TabModel>();
        foreach (TabModel tab in Tabs)
        {
            if (tab.IsPlacement)
            {
                continue;
            }

            int at = own.Count;
            while (at > 0 && own[at - 1].Order > tab.Order)
            {
                at--;
            }
            own.Insert(at, tab);
        }

        List<TabModel> sorted = new List<TabModel>();
        foreach (TabModel tab in own)
        {
            if (tab.ParentId != null && FindTab(tab.ParentId) != null)
            {
                continue;
            }

            sorted.Add(tab);
            foreach (TabModel child in own)
            {
                if (child.ParentId == tab.Id)
                {
                    sorted.Add(child);
                }
            }
        }

        return sorted;
    }

    public void MoveTab(TabModel moving, TabModel target, bool after)
    {
        List<TabModel> sorted = SortedTabs();
        sorted.Remove(moving);
        int index = sorted.IndexOf(target);
        if (index < 0)
        {
            return;
        }

        sorted.Insert(after ? index + 1 : index, moving);
        for (int i = 0; i < sorted.Count; i++)
        {
            sorted[i].Order = 100 + i;
        }
    }

    public TabModel? FindTabOf(OfferModel wanted)
    {
        foreach (TabModel tab in Tabs)
        {
            if (tab.Offers.Contains(wanted))
            {
                return tab;
            }
        }

        return null;
    }

    public TabModel? FindTab(string id)
    {
        foreach (TabModel tab in Tabs)
        {
            if (tab.Id == id)
            {
                return tab;
            }
        }

        return null;
    }
}
