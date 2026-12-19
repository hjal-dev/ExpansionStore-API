using System.Windows;
using System.Windows.Controls;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private Window? _itemsWindow;
    private Window? _designWindow;

    private Window DesignWindow => _designWindow ?? this;

    private void ToggleDesignWindow(object sender, RoutedEventArgs args)
    {
        if (_designWindow != null)
        {
            _designWindow.Close();
            return;
        }

        _designWindow = DetachWorkspace(DesignHost, DesignNav, DesignPopout, "Design", 1040, 620);
        foreach (System.Windows.Input.CommandBinding binding in CommandBindings)
        {
            _designWindow.CommandBindings.Add(binding);
        }
        ShowDetachedWorkspace(_designWindow, DesignNav);
        ShowPage();
    }

    private void ToggleItemsWindow(object sender, RoutedEventArgs args)
    {
        if (_itemsWindow != null)
        {
            _itemsWindow.Close();
            return;
        }

        _itemBrowser?.HideSuggestions();
        _itemsWindow = DetachWorkspace(ItemsHost, ItemsNav, (Button)sender, "Items", 760, 500);
        ShowDetachedWorkspace(_itemsWindow, ItemsNav);
        _itemBrowser?.FocusSearch();
    }

    private Window DetachWorkspace(ContentControl host, Button nav, Button toggle, string title, double minWidth, double minHeight)
    {
        object content = host.Content;
        host.Content = null;
        Window window = new Window
        {
            Owner = this,
            Title = title + " - Expansion Store Studio",
            Icon = Icon,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(Width, SystemParameters.WorkArea.Width),
            Height = Math.Min(Height, SystemParameters.WorkArea.Height),
            MinWidth = minWidth,
            MinHeight = minHeight,
            FontSize = FontSize,
            Content = content,
        };
        window.SetResourceReference(BackgroundProperty, "PageBrush");
        window.SetResourceReference(ForegroundProperty, "TextBrush");
        window.SetResourceReference(FontFamilyProperty, "DisplayFont");
        window.PreviewKeyDown += OnKey;
        toggle.Content = "Dock back";
        toggle.ToolTip = "Return " + title + " to Studio";
        window.Closing += (_, _) =>
        {
            if (window == _designWindow && _fullscreen)
            {
                SetFullscreen(false);
            }
        };
        window.Closed += (_, _) =>
        {
            window.Content = null;
            host.Content = content;
            if (nav == DesignNav)
            {
                _designWindow = null;
            }
            else
            {
                _itemsWindow = null;
            }
            toggle.Content = "Pop out";
            toggle.ToolTip = "Open " + title + " in a separate window";
            SwitchWorkspace(nav);
            if (nav == DesignNav)
            {
                ShowPage();
            }
        };
        return window;
    }

    private void ShowDetachedWorkspace(Window window, Button nav)
    {
        if (nav != DesignNav && _designWindow == null)
        {
            SwitchWorkspace(DesignNav);
        }
        else if (nav != ItemsNav && _itemsWindow == null && ItemsHost.Content != null)
        {
            SwitchWorkspace(ItemsNav);
        }
        else
        {
            SettingsHost.Content ??= BuildSettings();
            SwitchWorkspace(SettingsNav);
        }

        window.Show();
        window.Activate();
    }
}
