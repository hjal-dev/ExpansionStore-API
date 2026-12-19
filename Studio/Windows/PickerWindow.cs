using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ExpansionStore.App.Windows;

public class PickerWindow : Window
{
    protected readonly DockPanel Root = new DockPanel();
    protected readonly TextBox Search = new TextBox();
    protected readonly TextBlock Count = new TextBlock();
    private readonly DockPanel _searchRow = new DockPanel();

    protected PickerWindow(string title, double width, double height)
    {
        Title = title;
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = width;
        Height = height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;
        Root.Margin = new Thickness(12);
        Root.Background = Ui.Brush("PageBrush");
        Content = Root;

        Search.ToolTip = "Type part of a name or an id";
        TextBlock searchLabel = new TextBlock();
        searchLabel.Text = "Search";
        searchLabel.Foreground = Ui.Brush("DimBrush");
        searchLabel.VerticalAlignment = VerticalAlignment.Center;
        searchLabel.Margin = new Thickness(0, 0, 10, 0);
        _searchRow.Children.Add(searchLabel);
        _searchRow.Children.Add(Search);
        DockPanel.SetDock(_searchRow, Dock.Top);

        DockPanel bottom = new DockPanel();
        bottom.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(bottom, Dock.Bottom);
        Button choose = new Button();
        choose.Content = "Use selected";
        choose.IsDefault = true;
        choose.Style = (Style)Application.Current.FindResource("GoldButton");
        choose.Click += delegate
        {
            Accept();
        };
        DockPanel.SetDock(choose, Dock.Right);
        Button cancel = new Button();
        cancel.Content = "Cancel";
        cancel.IsCancel = true;
        cancel.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(cancel, Dock.Right);
        bottom.Children.Add(choose);
        bottom.Children.Add(cancel);
        Count.Foreground = Ui.Brush("DimBrush");
        Count.VerticalAlignment = VerticalAlignment.Center;
        bottom.Children.Add(Count);
        Root.Children.Add(bottom);
        Root.Children.Add(_searchRow);

        Loaded += delegate
        {
            Search.Focus();
        };
    }

    protected virtual void Accept()
    {
        DialogResult = true;
    }

    protected void HideSearch()
    {
        _searchRow.Visibility = Visibility.Collapsed;
    }

    protected static bool Matches(string[] words, string text)
    {
        foreach (string word in words)
        {
            if (!text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    protected string[] Words()
    {
        return Search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    protected static GridViewColumn Column(string title, string property, double width)
    {
        GridViewColumn column = new GridViewColumn();
        column.Header = title;
        column.Width = width;
        column.DisplayMemberBinding = new Binding(property);
        return column;
    }
}
