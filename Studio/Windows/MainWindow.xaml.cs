using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ProjectTree _tree = new ProjectTree();
    private readonly StorePreview _preview = new StorePreview();
    private readonly DispatcherTimer _pause = new DispatcherTimer();
    private readonly List<string> _undo = new List<string>();
    private readonly List<string> _redo = new List<string>();
    private SptInstall? _install;
    private Snapshot? _snapshot;
    private StorePage? _storePage;
    private TabProject _project = new TabProject();
    private TabModel? _tab;
    private OfferModel? _offer;
    private string _browsing = "";
    private string _product = "";
    private string _page = "Look";
    private string _current = "";
    private bool _details;
    private bool _unsaved;
    private bool _inStore;
    private ItemBrowser? _itemBrowser;

    public MainWindow(AppSettings settings)
    {
        _settings = settings;
        ApplyAppearance();
        InitializeComponent();
        ApplySidebarMode(settings.CompactSidebar);
        SwitchWorkspace(DesignNav);
        Centre.SizeChanged += delegate
        {
            ViewControls.Orientation = Centre.ActualWidth < 610 ? Orientation.Vertical : Orientation.Horizontal;
        };
        TreeHost.Content = _tree;
        PreviewHost.Content = _preview;
        CloserBox.IsChecked = settings.ZoomedIn;
        _preview.Closer = settings.ZoomedIn;

        AddCommand(ApplicationCommands.Save, () => SaveWork());
        AddCommand(ApplicationCommands.New, () => OnNew(this, new RoutedEventArgs()));
        AddCommand(ApplicationCommands.Open, () => OnOpen(this, new RoutedEventArgs()));
        PreviewKeyDown += OnKey;
        Closing += OnClosing;

        _pause.Interval = TimeSpan.FromMilliseconds(600);
        _pause.Tick += delegate
        {
            Remember();
        };
        _preview.Received += OnPreviewMessage;
        ConnectTree();
        BuildAddBar();
        BuildGuide();
        StartNewProject();
    }

    private void AddCommand(RoutedCommand command, Action run)
    {
        CommandBindings.Add(
            new CommandBinding(
                command,
                (sender, e) => run(),
                (sender, e) =>
                {
                    e.CanExecute = !_fullscreen && Root.IsVisible && sender == DesignWindow;
                }
            )
        );
    }

    public TabProject Project
    {
        get { return _project; }
    }

    public StorePreview Preview
    {
        get { return _preview; }
    }

    public ProjectTree Tree
    {
        get { return _tree; }
    }

    public OfferModel? SelectedOffer
    {
        get { return _offer; }
    }

    private void ShowTitle()
    {
        ProjectName.Text = _project.Name;
        int cards = 0;
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel offer in tab.Offers)
            {
                cards += offer.Linked ? 0 : 1;
            }
        }
        ProjectNote.Text =
            "v"
            + _project.Version
            + "    /    "
            + cards
            + (cards == 1 ? " card" : " cards")
            + (
                _unsaved ? "    /    Unsaved"
                : _project.Folder != null && !_inStore ? "    /    Draft"
                : ""
            );
        _guide.Refresh();
    }

    private void ShowAll()
    {
        ShowTitle();
        ShowHistory();
        ShowTree();
        ShowPage();
        ShowEditor();
    }

    private void ShowTree()
    {
        _tree.Show(_project, _snapshot, _install, _tab, _offer, SearchBox.Text);
    }

    private void CardChanged()
    {
        Changed();
        ShowTree();
        ShowPage();
        ShowEditorTitle();
        ShowGivesLabel();
    }

    private void ShowGivesLabel()
    {
        foreach (object child in EditorTabs.Children)
        {
            if (_offer != null && child is Button button && button.Tag as string == "Gives")
            {
                button.Content = _offer.GivesNothing ? "Gives (empty)" : "Gives";
            }
        }
    }

    private void Rebuild()
    {
        Changed();
        ShowAll();
    }

    private void ConnectTree()
    {
        _tree.Picked += Select;
        _tree.AddTab += delegate
        {
            AddTab(null);
        };
        _tree.AddSubTab += delegate(TabModel parent)
        {
            AddTab(parent.Id);
        };
        _tree.AddToStore += OnAddToStore;
        _tree.CopyTab += CopyTab;
        _tree.DeleteTab += DeleteTab;
        _tree.CopyCard += CopyCard;
        _tree.DeleteCard += DeleteCard;
        _tree.TabDropped += DropTab;
        _tree.CardDropped += DropCard;
    }

    private void GoTo(TabModel? tab, OfferModel? offer)
    {
        _tab = tab;
        _offer = offer;
        _browsing = "";
        _product = "";
        _details = false;
    }

    private TabModel? FirstTab()
    {
        List<TabModel> sorted = _project.SortedTabs();
        if (sorted.Count > 0)
        {
            return sorted[0];
        }

        return _project.Tabs.Count > 0 ? _project.Tabs[0] : null;
    }

    public void Select(TabModel tab, OfferModel? offer)
    {
        bool samePlace = tab == _tab;
        _tab = tab;
        _offer = offer;
        _browsing = "";
        _details = false;
        if (!samePlace || offer == null || (_product.Length > 0 && _product != offer.Id))
        {
            _product = _product.Length > 0 && offer != null ? offer.Id : "";
        }
        ShowAll();
    }

    private System.Windows.Controls.Button? _addCardButton;
    private System.Windows.Controls.Button? _moreCardTypes;

    private void BuildAddBar()
    {
        _addCardButton = Ui.GoldButton(
            AddBar,
            "+ Card",
            delegate
            {
                AddCard(false);
            },
            "A normal card for one thing"
        );
        Button more = Ui.Button(AddBar, "More", ShowCardMenu, "Group cards, outfits, hideout sets and kits");
        _moreCardTypes = more;
        CardMenu.SetResourceReference(FontFamilyProperty, "DisplayFont");
        CardMenu.PlacementTarget = more;
        CardMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        AddCardType(
            "Group card",
            "\uE8F1",
            delegate
            {
                AddCard(true);
            }
        );
        AddCardType("Outfit", "\uE77B", OnAddOutfit);
        AddCardType("Hideout set", "\uE80F", OnAddHideoutSet);
        AddCardType("Upgrade kit", "\uE898", OnAddUpgradeKit);
        AddCardType("Craft kit", "\uE90F", OnAddCraftKit);
    }

    public ContextMenu CardMenu { get; private set; } = new ContextMenu();

    private void ShowCardMenu()
    {
        CardMenu.IsOpen = true;
    }

    private void AddCardType(string name, string glyph, Action create)
    {
        MenuItem option = new MenuItem();
        option.Header = name;
        option.Icon = new TextBlock
        {
            Text = glyph,
            FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        };
        option.Click += delegate
        {
            create();
        };
        CardMenu.Items.Add(option);
    }

    private bool NeedSnapshot()
    {
        if (_snapshot != null && _install != null)
        {
            return true;
        }

        Ui.Warn("Pick your SPT folder in the sidebar. The server must have been started once.");
        return false;
    }

    public static string? AskForPicture()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Pick a picture";
        dialog.Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*";
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
