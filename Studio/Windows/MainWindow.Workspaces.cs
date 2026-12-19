using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private AddonsWindow? _addons;

    private void OnDesign(object sender, RoutedEventArgs args)
    {
        SwitchWorkspace(DesignNav);
    }

    private void OpenGuide(object sender, RoutedEventArgs args)
    {
        SwitchWorkspace(DesignNav);
        OnGuide(sender, args);
    }

    private void SwitchWorkspace(Button selected)
    {
        Window? detached =
            selected == DesignNav ? _designWindow
            : selected == ItemsNav ? _itemsWindow
            : null;
        if (detached != null)
        {
            if (detached.WindowState == WindowState.Minimized)
            {
                detached.WindowState = WindowState.Normal;
            }
            detached.Activate();
            return;
        }

        _itemBrowser?.HideSuggestions();
        DesignNav.ToolTip = "Edit the store (" + GestureText(Shortcut("Design")) + ")";
        ItemsNav.ToolTip = "Browse items (" + GestureText(Shortcut("Items")) + ")";
        AddonsNav.ToolTip = "Installed add-ons (" + GestureText(Shortcut("Add-ons")) + ")";
        SettingsNav.ToolTip = "Studio settings (" + GestureText(Shortcut("Settings")) + ")";
        DesignHost.Visibility = selected == DesignNav ? Visibility.Visible : Visibility.Collapsed;
        ItemsHost.Visibility = selected == ItemsNav ? Visibility.Visible : Visibility.Collapsed;
        AddonsHost.Visibility = selected == AddonsNav ? Visibility.Visible : Visibility.Collapsed;
        SettingsHost.Visibility = selected == SettingsNav ? Visibility.Visible : Visibility.Collapsed;
        foreach (Button button in new Button[] { DesignNav, ItemsNav, AddonsNav, SettingsNav })
        {
            bool active = button == selected;
            button.IsEnabled = !active;
            button.Background = active ? Ui.Brush("GoldBrush") : Brushes.Transparent;
            button.BorderBrush = active ? Ui.Brush("GoldBrush") : Brushes.Transparent;
            button.Foreground = Ui.Brush(active ? "AccentForegroundBrush" : "DimBrush");
        }
        if (selected == ItemsNav)
        {
            Dispatcher.BeginInvoke(() => _itemBrowser?.FocusSearch());
        }
    }

    private DockPanel ToolPage(Window tool, string title, string summary)
    {
        DockPanel page = new DockPanel();
        page.Background = Ui.Brush("PageBrush");
        page.SetResourceReference(System.Windows.Documents.TextElement.FontFamilyProperty, "DisplayFont");
        DockPanel header = new DockPanel();
        header.Margin = new Thickness(22, 16, 22, 10);
        DockPanel.SetDock(header, Dock.Top);
        page.Children.Add(header);
        if (tool is AddonsWindow addons)
        {
            DockPanel.SetDock(addons.SaveButton, Dock.Right);
            header.Children.Add(addons.SaveButton);
        }
        if (tool is ItemBrowser)
        {
            Button popout = new Button { Content = "Pop out", ToolTip = "Open Items in a separate window" };
            popout.Click += ToggleItemsWindow;
            DockPanel.SetDock(popout, Dock.Right);
            header.Children.Add(popout);
        }
        TextBlock name = new TextBlock();
        name.Text = title;
        name.FontSize = 23;
        name.FontWeight = FontWeights.SemiBold;
        name.Margin = new Thickness(0, 0, 18, 0);
        header.Children.Add(name);
        TextBlock count = new TextBlock();
        count.Text = summary;
        count.Foreground = Ui.Brush("DimBrush");
        count.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(count);
        FrameworkElement content = (FrameworkElement)tool.Content;
        content.Margin = new Thickness(22, 4, 22, 16);
        tool.Content = null;
        page.Children.Add(content);
        return page;
    }

    private void OnAddons(object sender, RoutedEventArgs args)
    {
        if (!NeedSnapshot())
        {
            return;
        }
        if (_addons == null)
        {
            _addons = new AddonsWindow(_snapshot!, _install!, true);
            AddonsHost.Content = ToolPage(_addons, "Installed add-ons", _snapshot!.Addons.Count + " installed");
        }
        SwitchWorkspace(AddonsNav);
    }

    private void OnBrowseItems(object sender, RoutedEventArgs args)
    {
        if (!NeedSnapshot())
        {
            return;
        }
        if (_itemBrowser == null)
        {
            _itemBrowser = new ItemBrowser(_snapshot!, _install!, browserSettings: _settings);
            _itemBrowser.Guide.Closed += delegate
            {
                _settings.PictureGuideSeen = true;
                _settings.Save();
            };
            ItemsHost.Content = ToolPage(_itemBrowser, "Item library", "");
            if (!_settings.PictureGuideSeen)
            {
                _itemBrowser.Guide.Open(0);
            }
        }
        SwitchWorkspace(ItemsNav);
    }

    private bool MayLeaveAddons()
    {
        if (_addons?.HasChanges != true)
        {
            return true;
        }
        SwitchWorkspace(AddonsNav);
        return Ui.Ask("Discard unsaved add-on settings?");
    }

    private void ResetWorkspaces()
    {
        _itemsWindow?.Close();
        _designWindow?.Close();
        SwitchWorkspace(DesignNav);
        ItemsHost.Content = null;
        AddonsHost.Content = null;
        _itemBrowser?.Close();
        _itemBrowser = null;
        _addons?.Close();
        _addons = null;
    }
}
