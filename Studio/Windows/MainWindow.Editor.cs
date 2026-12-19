using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private void ShowEditor()
    {
        EditorTabs.Children.Clear();
        EditorPanel.Children.Clear();
        EditorButtons.Children.Clear();
        EditorBottom.Visibility = Visibility.Collapsed;
        ShowEditorTitle();

        if (_details)
        {
            ShowDetails();
            return;
        }
        if (_browsing.Length > 0)
        {
            ShowBrowsing();
            return;
        }
        if (_tab == null)
        {
            Ui.Label(EditorPanel, "No tabs yet. Press '+ New tab' or '+ Add' on the left.");
            return;
        }
        if (_offer == null)
        {
            ShowTabEditor(_tab);
            return;
        }
        if (_snapshot == null || _install == null)
        {
            Ui.Label(EditorPanel, "Select your SPT folder to begin.");
            return;
        }

        ShowCardEditor(_tab, _offer);
    }

    private void ShowEditorTitle()
    {
        if (_details)
        {
            EditorTitle.Text = "Add-on details";
            EditorNote.Text = "Shown when someone installs it";
        }
        else if (_browsing.Length > 0)
        {
            EditorTitle.Text = _browsingTitle;
            EditorNote.Text = "";
        }
        else if (_offer != null)
        {
            EditorTitle.Text = _offer.Shown.Name;
            EditorNote.Text = (_offer.Shown.IsGroup ? "Group card in " : "Card in ") + (_tab?.ShownName(_snapshot) ?? "");
        }
        else if (_tab != null)
        {
            EditorTitle.Text = _tab.ShownName(_snapshot);
            EditorNote.Text =
                _tab.IsPlacement ? "Your cards in a store tab"
                : _tab.ParentId == null ? "Your own tab"
                : "Your own sub-tab";
        }
        else
        {
            EditorTitle.Text = "Nothing selected";
            EditorNote.Text = "";
        }
        EditorNote.Visibility = EditorNote.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ShowDetails()
    {
        Ui.TextField(
            EditorPanel,
            "Name",
            _project.Name,
            delegate(string text)
            {
                _project.Name = text;
                Changed();
            }
        );
        Ui.TextField(
            EditorPanel,
            "Author",
            _project.Author,
            delegate(string text)
            {
                _project.Author = text;
                _settings.Author = text;
                Changed();
            }
        );
        Ui.TextField(
            EditorPanel,
            "Version",
            _project.Version,
            delegate(string text)
            {
                _project.Version = text;
                Changed();
            }
        );
        Ui.TextField(
            EditorPanel,
            "Description",
            _project.Description,
            delegate(string text)
            {
                _project.Description = text;
                Changed();
            },
            true
        );
        if (_snapshot == null)
        {
            return;
        }

        Ui.Heading(EditorPanel, "What's in it");
        foreach (KeyValuePair<string, string> line in ExportSummary.Lines(_project, _snapshot))
        {
            if (line.Key != "Author")
            {
                Ui.Label(EditorPanel, line.Key);
                TextBlock value = new TextBlock();
                value.Text = line.Value;
                value.TextWrapping = TextWrapping.Wrap;
                EditorPanel.Children.Add(value);
            }
        }
        if (_project.Folder != null)
        {
            Ui.Label(EditorPanel, "Saved in " + _project.Folder);
        }
    }

    private void ShowBrowsing()
    {
        TabEntry? tab = _snapshot?.FindTab(_browsing);
        if (tab == null)
        {
            return;
        }

        if (!tab.OpenForCards)
        {
            Ui.Label(EditorPanel, "Add-ons can't put cards in this tab.");
            return;
        }

        Ui.Label(EditorPanel, "Your cards go above or below the store's cards.");
        WrapPanel buttons = Ui.Buttons(EditorPanel);
        Ui.GoldButton(
            buttons,
            "Put cards at the top",
            delegate
            {
                AddToStore(tab.Id, true, new List<OfferModel>());
            }
        );
        Ui.Button(
            buttons,
            "Put cards at the bottom",
            delegate
            {
                AddToStore(tab.Id, false, new List<OfferModel>());
            }
        );
    }

    private void ShowTabEditor(TabModel tab)
    {
        TabEditor editor = new TabEditor(this, EditorPanel, _project, tab, _snapshot, _install);
        editor.Edited += CardChanged;
        editor.Rebuilt += Rebuild;
        editor.Show();

        EditorBottom.Visibility = Visibility.Visible;
        if (!tab.IsPlacement)
        {
            if (tab.ParentId == null)
            {
                Ui.Button(
                    EditorButtons,
                    "+ Sub-tab",
                    delegate
                    {
                        AddTab(tab.Id);
                    }
                );
            }
            Ui.Button(
                EditorButtons,
                "Duplicate tab",
                delegate
                {
                    CopyTab(tab);
                }
            );
        }
        Ui.Button(
            EditorButtons,
            tab.IsPlacement ? "Remove from the store tab" : "Delete tab",
            delegate
            {
                DeleteTab(tab);
            }
        );
    }

    private void ShowCardEditor(TabModel tab, OfferModel offer)
    {
        string page = offer.Linked ? "Look" : _page;
        if (!offer.Linked)
        {
            AddEditorTab("Look", page, offer);
            AddEditorTab("Gives", page, offer);
            AddEditorTab("Locks", page, offer);
        }

        OfferEditor editor = new OfferEditor(this, EditorPanel, _project, tab, offer, _snapshot!, _install!);
        editor.CardChanged += CardChanged;
        editor.Edited += Changed;
        editor.Rebuilt += Rebuild;
        editor.PasteAsked += PasteFromClipboard;
        if (page == "Gives")
        {
            editor.ShowGives();
            if (_pickHideoutSet)
            {
                _pickHideoutSet = false;
                Dispatcher.BeginInvoke(new Action(editor.PickHideoutSet));
            }
        }
        else if (page == "Locks")
        {
            editor.ShowLocksPage();
        }
        else
        {
            editor.ShowLook();
        }

        EditorBottom.Visibility = Visibility.Visible;
        if (offer.Linked)
        {
            TabModel? home = offer.Source == null ? null : _project.FindTabOf(offer.Source);
            if (home != null)
            {
                Ui.Button(
                    EditorButtons,
                    "Go to the original",
                    delegate
                    {
                        Select(home, offer.Source);
                    }
                );
            }
            Ui.Button(
                EditorButtons,
                "Take out of this tab",
                delegate
                {
                    DeleteCard(tab, offer);
                }
            );
            return;
        }
        Ui.Button(
            EditorButtons,
            "Duplicate card",
            delegate
            {
                CopyCard(tab, offer);
            }
        );
        Ui.Button(
            EditorButtons,
            "Delete card",
            delegate
            {
                DeleteCard(tab, offer);
            },
            "Delete"
        );
    }

    private void AddEditorTab(string name, string page, OfferModel offer)
    {
        bool picked = name == page;
        string label = name;
        if (name == "Gives" && offer.GivesNothing)
        {
            label = "Gives (empty)";
        }

        Button button = new Button();
        button.Content = label;
        button.Tag = name;
        button.FontSize = 15;
        button.Background = Brushes.Transparent;
        button.BorderThickness = new Thickness(0, 0, 0, 3);
        button.BorderBrush = picked ? Ui.Brush("GoldBrush") : Brushes.Transparent;
        button.Foreground = picked ? Ui.Brush("TextBrush") : Ui.Brush("DimBrush");
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.Padding = new Thickness(0, 6, 0, 8);
        button.Click += delegate
        {
            ShowEditorPage(name);
        };
        EditorTabs.Children.Add(button);
    }

    public void ShowEditorPage(string name)
    {
        _page = name;
        ShowEditor();
        EditorScroll.ScrollToTop();
    }
}
