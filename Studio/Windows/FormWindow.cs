using System.Windows;
using System.Windows.Controls;

namespace ExpansionStore.App.Windows;

public class FormWindow : Window
{
    protected readonly StackPanel Form = new StackPanel();
    private readonly Button _accept = new Button();

    protected FormWindow(string title, string accept, double width, double height)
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

        DockPanel root = new DockPanel();
        root.Background = Ui.Brush("PageBrush");
        Content = root;

        StackPanel bottom = new StackPanel();
        bottom.Orientation = Orientation.Horizontal;
        bottom.HorizontalAlignment = HorizontalAlignment.Right;
        bottom.Margin = new Thickness(16, 10, 16, 12);
        Button cancel = new Button();
        cancel.Content = "Cancel";
        cancel.IsCancel = true;
        cancel.Margin = new Thickness(0, 0, 8, 0);
        bottom.Children.Add(cancel);
        _accept.Content = accept;
        _accept.IsDefault = true;
        _accept.Style = (Style)Application.Current.FindResource("GoldButton");
        _accept.Click += delegate
        {
            string? problem = Problem();
            if (problem != null)
            {
                Ui.Warn(problem);
                return;
            }
            DialogResult = true;
        };
        bottom.Children.Add(_accept);
        Border footer = new Border();
        footer.Background = Ui.Brush("PanelBrush");
        footer.BorderBrush = Ui.Brush("LineBrush");
        footer.BorderThickness = new Thickness(0, 1, 0, 0);
        footer.Child = bottom;
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        ScrollViewer scroll = new ScrollViewer();
        scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        Form.Margin = new Thickness(16, 4, 16, 8);
        scroll.Content = Form;
        root.Children.Add(scroll);
    }

    protected void AllowAccept(bool allowed)
    {
        _accept.IsEnabled = allowed;
    }

    protected virtual string? Problem()
    {
        return null;
    }
}
