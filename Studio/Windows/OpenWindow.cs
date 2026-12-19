using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public class OpenWindow : Window
{
    private readonly SptInstall _install;

    public OpenWindow(SptInstall install)
    {
        _install = install;
        Title = "Open an add-on";
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = 640;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(12, 0, 12, 12);
        root.Background = Ui.Brush("PageBrush");
        Content = root;

        Button other = new Button();
        other.Content = "Another folder...";
        other.HorizontalAlignment = HorizontalAlignment.Left;
        other.Margin = new Thickness(0, 12, 0, 0);
        other.Click += delegate
        {
            PickOther();
        };
        DockPanel.SetDock(other, Dock.Bottom);
        root.Children.Add(other);

        ScrollViewer scroll = new ScrollViewer();
        scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        StackPanel list = new StackPanel();
        list.Margin = new Thickness(0, 0, 14, 0);
        scroll.Content = list;
        root.Children.Add(scroll);

        Ui.Heading(list, "Your saved work");
        AddProjects(list, Projects.FindSaved(), "Nothing yet. 'Save' puts your work here.");
        Ui.Heading(list, "In your store");
        AddProjects(list, Projects.FindInStore(install), "None yet.");
    }

    public string Picked { get; private set; } = "";

    private void AddProjects(Panel into, List<SavedProject> projects, string none)
    {
        if (projects.Count == 0)
        {
            Ui.Label(into, none);
            return;
        }

        foreach (SavedProject project in projects)
        {
            StackPanel text = new StackPanel();
            TextBlock name = new TextBlock();
            name.Text = project.Name;
            name.FontSize = 15;
            text.Children.Add(name);
            TextBlock note = new TextBlock();
            note.Text =
                "Saved "
                + project.SavedAt.ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture)
                + ", "
                + Path.GetFileName(project.Folder)
                + (project.HasNewerWork ? ". You have newer work above" : "");
            note.Foreground = Ui.Brush("DimBrush");
            note.TextTrimming = TextTrimming.CharacterEllipsis;
            text.Children.Add(note);

            Button row = new Button();
            row.Content = text;
            row.ToolTip = project.Folder;
            row.HorizontalAlignment = HorizontalAlignment.Stretch;
            row.HorizontalContentAlignment = HorizontalAlignment.Left;
            row.Padding = new Thickness(14, 9, 14, 9);
            row.Margin = new Thickness(0, 6, 0, 0);
            row.Click += delegate
            {
                Pick(project.Folder);
            };
            into.Children.Add(row);
        }
    }

    private void PickOther()
    {
        OpenFolderDialog dialog = new OpenFolderDialog();
        dialog.Title = "Pick the add-on's folder (the one with addon.json in it)";
        dialog.InitialDirectory = _install.ExtensionsFolder;
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (!File.Exists(Path.Combine(dialog.FolderName, "addon.json")))
        {
            Ui.Warn("No addon.json in that folder.");
            return;
        }

        Pick(dialog.FolderName);
    }

    private void Pick(string folder)
    {
        Picked = folder;
        DialogResult = true;
    }
}
