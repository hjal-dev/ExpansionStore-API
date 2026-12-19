using System.Windows;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    public static readonly DependencyProperty SidebarCompactProperty = DependencyProperty.Register(
        nameof(SidebarCompact),
        typeof(bool),
        typeof(MainWindow)
    );

    public bool SidebarCompact
    {
        get { return (bool)GetValue(SidebarCompactProperty); }
    }

    private void ApplySidebarMode(bool compact)
    {
        SetValue(SidebarCompactProperty, compact);
        Rail.Width = compact ? 64 : 155;
        SidebarToggle.Tag = compact ? "\uE76C" : "\uE76B";
        string label = compact ? "Expand sidebar" : "Collapse sidebar";
        SidebarToggle.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(SidebarToggle, label);
    }

    private void ToggleSidebar(object sender, RoutedEventArgs args)
    {
        _settings.CompactSidebar = !SidebarCompact;
        ApplySidebarMode(_settings.CompactSidebar);
        _settings.Save();
    }
}
