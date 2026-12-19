namespace ExpansionStore.App.Data;

public partial class ProjectChecker
{
    private readonly TabProject _project;
    private readonly Snapshot _snapshot;
    private readonly HashSet<string> _ids = new HashSet<string>();
    private readonly List<CheckResult> _results = new List<CheckResult>();

    private TabModel? _tab;
    private OfferModel? _offer;
    private string _where = "";

    private ProjectChecker(TabProject project, Snapshot snapshot)
    {
        _project = project;
        _snapshot = snapshot;
    }

    public static List<CheckResult> Check(TabProject project, Snapshot snapshot)
    {
        ProjectChecker checker = new ProjectChecker(project, snapshot);
        checker.Run();
        return checker._results;
    }

    private void Error(string text)
    {
        _results.Add(new CheckResult(true, _where + text, _tab, _offer));
    }

    private void Warn(string text)
    {
        _results.Add(new CheckResult(false, _where + text, _tab, _offer));
    }

    private void Run()
    {
        if (string.IsNullOrWhiteSpace(_project.Name))
        {
            Error("The add-on needs a name.");
        }
        if (Ids.Slug(_project.Id) != _project.Id)
        {
            Error("The add-on id may only use a-z, 0-9 and single dashes.");
        }
        if (!System.Version.TryParse(_project.Version, out System.Version? _))
        {
            Error("The version has to look like 1.0.0.");
        }
        if (_project.Tabs.Count == 0)
        {
            Error("There are no tabs yet.");
        }

        foreach (TabModel tab in _project.Tabs)
        {
            _tab = tab;
            _offer = null;
            _where = (tab.IsPlacement ? "In the store's " : "Tab '") + tab.ShownName(_snapshot) + (tab.IsPlacement ? ": " : "': ");
            if (tab.IsPlacement)
            {
                CheckPlacement(tab);
            }
            else
            {
                CheckTab(tab);
            }

            foreach (OfferModel offer in tab.Offers)
            {
                _offer = offer;
                _where = tab.ShownName(_snapshot) + " / " + offer.Shown.Name + ": ";
                CheckOffer(tab, offer);
            }
        }
    }

    private void CheckPlacement(TabModel tab)
    {
        TabEntry? target = _snapshot.FindTab(tab.TargetTabId!);
        if (target == null)
        {
            Error("the store doesn't have this tab any more.");
        }
        else if (!target.OpenForCards)
        {
            Error("add-ons can't put cards in this tab.");
        }
        if (tab.Offers.Count == 0)
        {
            Warn("no cards here yet.");
        }
    }

    private void CheckTab(TabModel tab)
    {
        if (string.IsNullOrWhiteSpace(tab.Name))
        {
            Error("it has no name.");
        }
        if (!Ids.IsValid(tab.Id) || !_ids.Add(tab.Id))
        {
            Error("its id is broken or used twice.");
        }
        if (tab.PageId != null && (!Ids.IsValid(tab.PageId) || !_ids.Add(tab.PageId)))
        {
            Error("its page id is broken or used twice.");
        }
        if (tab.Icon == null)
        {
            Warn("it has no icon.");
        }

        foreach (TabEntry other in _snapshot.Tabs)
        {
            if (other.Id == tab.Id && other.AddonId != _project.Id)
            {
                Error("the store already has a tab with this id ('" + other.Name + "').");
            }
        }

        bool hasChildren = false;
        foreach (TabModel other in _project.Tabs)
        {
            if (other.ParentId == tab.Id)
            {
                hasChildren = true;
            }
        }
        if (tab.Offers.Count == 0 && !hasChildren)
        {
            Warn("it has no offers.");
        }

        if (tab.ParentId == null)
        {
            return;
        }

        if (hasChildren)
        {
            Error("a sub-tab can't have sub-tabs of its own.");
        }

        if (_project.FindTab(tab.ParentId) != null)
        {
            return;
        }

        string parentId = _snapshot.TabAliases.TryGetValue(tab.ParentId, out string? moved) ? moved : tab.ParentId;
        foreach (TabEntry other in _snapshot.Tabs)
        {
            if (other.Id != parentId)
            {
                continue;
            }

            if (other.ParentId != null)
            {
                Error("'" + other.Name + "' is a sub-tab itself, so nothing can go under it.");
            }
            return;
        }

        Error("the tab it belongs under doesn't exist.");
    }

    private static bool Contains(IEnumerable<NamedEntry> entries, string id)
    {
        foreach (NamedEntry entry in entries)
        {
            if (entry.Id == id)
            {
                return true;
            }
        }

        return false;
    }
}
