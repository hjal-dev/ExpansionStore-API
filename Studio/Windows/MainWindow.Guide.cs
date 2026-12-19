using System.Windows;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private readonly GuideBar _guide = new GuideBar();

    public GuideBar Guide
    {
        get { return _guide; }
    }

    private void BuildGuide()
    {
        GuideHost.Content = _guide;
        _guide.Add(
            new GuideStep
            {
                Title = "Connect your SPT folder",
                Text = TextForFolder,
                Where = FolderButton,
                Done = delegate
                {
                    return _snapshot != null;
                },
                ActionName = "Pick SPT folder",
                Act = PickFolder,
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Set up your tab",
                Text = delegate
                {
                    return "Give your tab a name and an icon on the right. 'Location' makes it a main tab, or a sub-tab of a store tab like Apparel.";
                },
                Where = EditorSide,
                Done = TabIsSetUp,
                ActionName = "Show my tab",
                Act = ShowGuideTab,
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Add your first card",
                Text = delegate
                {
                    return "Use + Card for a single offer. Open More for groups, outfits, hideout sets and kits.";
                },
                Where = AddBar,
                Done = delegate
                {
                    return FirstCard(null) != null;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Name, price and picture",
                Text = delegate
                {
                    return "Set them under 'Look'. Without a picture, the card only shows its name.";
                },
                Where = EditorSide,
                Done = delegate
                {
                    return FirstCard(
                            delegate(OfferModel card)
                            {
                                return card.Card != null && !card.Name.StartsWith("New ", StringComparison.Ordinal);
                            }
                        ) != null;
                },
                ActionName = "Show 'Look'",
                Act = delegate
                {
                    ShowGuideCard("Look");
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Choose what the user gets",
                Text = delegate
                {
                    return "Add items, clothing or weapons under 'Gives'. You can also copy ids in 'Items' and press Ctrl+V on the card. Under 'Locks' you can require a level, task or trader.";
                },
                Where = EditorSide,
                Done = delegate
                {
                    return FirstCard(
                            delegate(OfferModel card)
                            {
                                return !card.GivesNothing;
                            }
                        ) != null;
                },
                ActionName = "Show 'Gives'",
                Act = delegate
                {
                    ShowGuideCard("Gives");
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Move cards and tabs",
                Text = delegate
                {
                    return "Drag cards on the store page, and tabs in the list on the left. To show a card in Hot too, drop it on Hot. Ctrl+Z undoes.";
                },
                Where = TreeHost,
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Save it to your store",
                Text = delegate
                {
                    return "'Save' keeps your work without changing your store. 'Check' lists what's missing. 'Install' puts it in your store. Restart the SPT server after that.";
                },
                Where = SaveButton,
                Done = delegate
                {
                    return _inStore && !_unsaved;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Share it with others",
                Text = delegate
                {
                    return "Fill in the add-on's name and your own name under 'Details'. 'Export' makes a zip that others extract into their SPT folder.";
                },
                Where = ExportButton,
                ActionName = "Show 'Details'",
                Act = delegate
                {
                    OnDetails(this, new RoutedEventArgs());
                },
            }
        );

        _guide.Moved += delegate(int step)
        {
            _settings.GuideStep = step;
            _settings.Save();
        };
        _guide.Closed += delegate
        {
            _settings.GuideSeen = true;
            _settings.GuideStep = 0;
            _settings.Save();
            Status.Text = "Guide closed.";
        };
    }

    private void OnGuide(object sender, RoutedEventArgs e)
    {
        if (!_guide.IsOpen)
        {
            ShowSide(true, true);
            ShowSide(false, true);
        }
        if (_guide.IsOpen)
        {
            _guide.Close();
        }
        else
        {
            _guide.Open(0);
        }
    }

    private string TextForFolder()
    {
        if (_snapshot != null)
        {
            return "Your SPT folder is connected. Press Next.";
        }
        if (_install != null && !_install.HasStoreFiles)
        {
            return "Files of the Expansion Store are missing in that folder. Install the server mod again, then pick the folder again.";
        }
        if (_install != null)
        {
            return "No store data yet. Start your SPT server once, then pick the folder again.";
        }

        return "Pick the folder SPT is installed in. Start the server once with the Expansion Store installed before you do this.";
    }

    private bool TabIsSetUp()
    {
        foreach (TabModel tab in _project.Tabs)
        {
            if (!tab.IsPlacement && tab.Icon != null && tab.Name.Length > 0 && tab.Name != "My tab" && tab.Name != "New tab")
            {
                return true;
            }
        }

        return false;
    }

    private OfferModel? FirstCard(Func<OfferModel, bool>? fits)
    {
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel card in tab.Offers)
            {
                if (!card.Linked && (fits == null || fits(card)))
                {
                    return card;
                }
            }
        }

        return null;
    }

    private void ShowGuideTab()
    {
        foreach (TabModel tab in _project.SortedTabs())
        {
            if (!tab.IsPlacement)
            {
                Select(tab, null);
                return;
            }
        }

        AddTab(null);
    }

    private void ShowGuideCard(string page)
    {
        OfferModel? card = _offer != null && !_offer.Linked ? _offer : FirstCard(null);
        TabModel? tab = card == null ? null : _project.FindTabOf(card);
        if (card == null || tab == null)
        {
            Ui.Warn("No card yet. Press '+ Card' first.");
            return;
        }

        _page = page;
        Select(tab, card);
    }
}
