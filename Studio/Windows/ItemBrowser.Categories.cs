using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    private readonly TreeView _tree = new TreeView();
    private readonly Dictionary<string, TreeViewItem> _nodes = new Dictionary<string, TreeViewItem>();
    private string _category = "";
    private string _treeShows = "";

    private void BuildTree()
    {
        _tree.Width = 226;
        _tree.Margin = new Thickness(0, 0, 12, 0);
        _tree.SelectedItemChanged += delegate
        {
            if (_quiet || _tree.SelectedItem is not TreeViewItem node)
            {
                return;
            }
            _category = (string)node.Tag;
            Fill();
        };
    }

    private void FillTree(string type, bool unused)
    {
        string shows = type + "|" + unused;
        if (_treeShows == shows)
        {
            return;
        }

        _treeShows = shows;
        _tree.Items.Clear();
        _nodes.Clear();
        AddNode(_tree.Items, type.Length == 0 ? "Everything" : type, "", _library.Find("", type, "", "", unused).Count);
        foreach (KeyValuePair<string, int> count in _categoryCounts)
        {
            int mark = count.Key.LastIndexOf(ItemLibrary.PathMark, StringComparison.Ordinal);
            string name = mark < 0 ? count.Key : count.Key.Substring(mark + ItemLibrary.PathMark.Length);
            bool hasParent = mark >= 0 && _nodes.ContainsKey(count.Key.Substring(0, mark));
            AddNode(hasParent ? _nodes[count.Key.Substring(0, mark)].Items : _tree.Items, name, count.Key, count.Value);
        }
        ChooseCategory(_category);
    }

    private void AddNode(ItemCollection into, string name, string path, int count)
    {
        TreeViewItem node = new TreeViewItem();
        node.Header = WithCount(name, count);
        node.Tag = path;
        node.ToolTip = path.Length > 0 ? path : null;
        into.Add(node);
        _nodes[path] = node;
    }

    private void ChooseCategory(string path)
    {
        _category = _nodes.ContainsKey(path) ? path : "";
        bool wasQuiet = _quiet;
        _quiet = true;
        TreeViewItem node = _nodes[_category];
        TreeViewItem? parent = node.Parent as TreeViewItem;
        while (parent != null)
        {
            parent.IsExpanded = true;
            parent = parent.Parent as TreeViewItem;
        }
        node.IsSelected = true;
        _quiet = wasQuiet;
        if (_category.Length > 0)
        {
            node.BringIntoView();
        }
    }
}
