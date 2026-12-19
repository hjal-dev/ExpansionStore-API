using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class CheckWindow : PickerWindow
{
    private readonly ListBox _list = new ListBox();

    public CheckWindow(List<CheckResult> results)
        : base("Check", 760, 460)
    {
        HideSearch();
        int errors = 0;
        foreach (CheckResult result in results)
        {
            ListBoxItem item = new ListBoxItem();
            TextBlock text = new TextBlock();
            text.Text = (result.IsError ? "Fix:  " : "Note:  ") + result.Text;
            text.TextWrapping = TextWrapping.Wrap;
            text.Foreground = result.IsError ? Ui.Brush("ErrorBrush") : Ui.Brush("TextBrush");
            item.Content = text;
            item.Tag = result;
            _list.Items.Add(item);
            if (result.IsError)
            {
                errors++;
            }
        }

        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.MouseDoubleClick += delegate
        {
            Accept();
        };
        Root.Children.Add(_list);
        Count.Text = errors + " to fix    /    " + (results.Count - errors) + " notes";
    }

    public CheckResult? Picked { get; private set; }

    protected override void Accept()
    {
        Picked = (_list.SelectedItem as ListBoxItem)?.Tag as CheckResult;
        if (Picked != null)
        {
            DialogResult = true;
        }
    }
}
