using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    private readonly DockPanel _bottom = new DockPanel();
    private readonly Button _guideButton = new Button();
    private bool _picking;

    public static List<LibraryEntry> Ask(
        Window owner,
        Snapshot snapshot,
        SptInstall install,
        string title,
        string type,
        string mod,
        bool one
    )
    {
        ItemBrowser browser = new ItemBrowser(snapshot, install);
        browser.Owner = owner;
        browser.StartPicking(title, type, mod, one);
        return browser.ShowDialog() == true ? browser.Selected() : new List<LibraryEntry>();
    }

    public void StartPicking(string title, string type, string mod, bool one)
    {
        _picking = true;
        Title = title;
        ShowInTaskbar = false;
        _guideButton.Visibility = Visibility.Collapsed;
        if (one)
        {
            _list.SelectionMode = SelectionMode.Single;
            _types.IsEnabled = false;
        }

        Button choose = new Button();
        choose.Content = "Use selected";
        choose.IsDefault = true;
        choose.Style = (Style)Application.Current.FindResource("GoldButton");
        choose.Click += delegate
        {
            AcceptPick();
        };
        Button cancel = new Button();
        cancel.Content = "Cancel";
        cancel.IsCancel = true;
        cancel.Margin = new Thickness(0, 0, 8, 0);
        _bottom.Children.Remove(_status);
        Place(_bottom, choose, Dock.Right);
        Place(_bottom, cancel, Dock.Right);
        _bottom.Children.Add(_status);
        _list.MouseDoubleClick += delegate(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(_list, source) != null)
            {
                AcceptPick();
            }
        };
        ShowOnly(type, "", mod);
    }

    public List<LibraryEntry> Selected()
    {
        List<LibraryEntry> selected = new List<LibraryEntry>();
        foreach (LibraryEntry entry in _list.SelectedItems)
        {
            selected.Add(entry);
        }

        return selected;
    }

    private void AcceptPick()
    {
        if (_list.SelectedItems.Count > 0)
        {
            DialogResult = true;
        }
    }
}
