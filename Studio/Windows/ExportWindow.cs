using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class ExportWindow : FormWindow
{
    public ExportWindow(TabProject project, Snapshot snapshot, List<CheckResult> results)
        : base("Export to share", "Choose where to save", 640, 510)
    {
        int errors = 0;
        foreach (CheckResult result in results)
        {
            if (result.IsError)
            {
                errors++;
            }
        }

        Ui.Heading(Form, project.Name + "  " + project.Version);
        foreach (KeyValuePair<string, string> line in ExportSummary.Lines(project, snapshot))
        {
            DockPanel row = new DockPanel();
            row.Margin = new Thickness(0, 4, 0, 0);
            TextBlock label = new TextBlock
            {
                Text = line.Key,
                Width = 170,
                Foreground = Ui.Brush("DimBrush"),
            };
            row.Children.Add(label);
            row.Children.Add(new TextBlock { Text = line.Value, TextWrapping = TextWrapping.Wrap });
            Form.Children.Add(row);
        }

        Ui.Heading(
            Form,
            errors > 0 ? errors + (errors == 1 ? " issue to fix" : " issues to fix")
                : results.Count > 0 ? "Ready to share" + (results.Count == 1 ? " with one note" : " with " + results.Count + " notes")
                : "Ready to share"
        );
        foreach (CheckResult result in results)
        {
            TextBlock text = new TextBlock();
            text.Text = result.Text;
            text.Foreground = result.IsError ? Ui.Brush("ErrorBrush") : Ui.Brush("DimBrush");
            text.TextWrapping = TextWrapping.Wrap;
            text.Margin = new Thickness(0, 4, 0, 0);
            Form.Children.Add(text);
        }
        if (errors > 0)
        {
            AllowAccept(false);
            return;
        }

        Ui.Heading(Form, "Package");
        AddRadio("Standalone ZIP for the SPT folder", true);
        AddRadio("expansion-store folder for a server mod", false);
    }

    public bool InsideMod { get; private set; }

    private void AddRadio(string label, bool alone)
    {
        RadioButton button = new RadioButton();
        button.Content = label;
        button.GroupName = "kind";
        button.IsChecked = alone;
        button.Margin = new Thickness(0, 6, 0, 0);
        button.Click += delegate
        {
            InsideMod = !alone;
        };
        Form.Children.Add(button);
    }
}

public static class ExportSummary
{
    public static List<KeyValuePair<string, string>> Lines(TabProject project, Snapshot snapshot)
    {
        int cards = 0;
        int groups = 0;
        string tabs = "";
        string store = "";
        foreach (TabModel tab in project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                if (offer.Linked)
                {
                    continue;
                }

                cards++;
                groups += offer.IsGroup ? 1 : 0;
            }

            string count = " (" + tab.Offers.Count + ")";
            if (tab.IsPlacement)
            {
                store += (store.Length > 0 ? ", " : "") + tab.ShownName(snapshot) + (tab.AtTop ? ", top" : ", bottom") + count;
            }
            else if (tab.ParentId != null && project.FindTab(tab.ParentId) == null)
            {
                store +=
                    (store.Length > 0 ? ", " : "") + "sub-tab " + tab.Name + " in " + Snapshot.NameOf(snapshot.Tabs, tab.ParentId) + count;
            }
            else
            {
                tabs += (tabs.Length > 0 ? ", " : "") + tab.Name + count;
            }
        }

        HashSet<string> files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long bytes = 0;
        foreach (ImageRef image in ProjectFiles.AllImages(project))
        {
            bool own =
                image.File != null && project.Folder != null && image.File.StartsWith(project.Folder, StringComparison.OrdinalIgnoreCase);
            if (own && File.Exists(image.File) && files.Add(image.File!))
            {
                bytes += new FileInfo(image.File!).Length;
            }
        }

        List<KeyValuePair<string, string>> lines = new List<KeyValuePair<string, string>>();
        lines.Add(new KeyValuePair<string, string>("Author", project.Author.Length > 0 ? project.Author : "Not filled in"));
        lines.Add(new KeyValuePair<string, string>("Own tabs", tabs.Length > 0 ? tabs : "None"));
        lines.Add(new KeyValuePair<string, string>("In the store's tabs", store.Length > 0 ? store : "Nothing"));
        lines.Add(
            new KeyValuePair<string, string>(
                "Cards",
                cards + (groups == 0 ? "" : " total, " + groups + (groups == 1 ? " group" : " groups"))
            )
        );
        lines.Add(
            new KeyValuePair<string, string>(
                "Pictures",
                files.Count + ", " + (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
            )
        );
        return lines;
    }
}
