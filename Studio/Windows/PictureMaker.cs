using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PictureMaker : Window
{
    private const double MostWidth = 620;
    private const double MostHeight = 600;
    private const double SmallestZoom = 0.05;
    private const double BiggestZoom = 8;
    private const double SnapDistance = 6;
    private const int MostUndo = 100;
    private readonly List<ExportedArt> _exports;
    private readonly HashSet<string> _wanted;
    private readonly int _width;
    private readonly int _height;
    private readonly double _scale;
    private readonly LayerView _view;
    private readonly ListBox _list = new ListBox();
    private readonly StackPanel _details = new StackPanel();
    private readonly List<PictureDesign> _undo = new List<PictureDesign>();
    private readonly List<PictureDesign> _redo = new List<PictureDesign>();
    private readonly Button _undoButton;
    private readonly Button _redoButton;
    private PictureDesign _design = new PictureDesign();
    private Slider? _sizeSlider;
    private Slider? _turnSlider;
    private TextBox? _textBox;
    private string _lastChange = "";
    private DateTime _lastChangeAt;
    private Point _dragStart;
    private PictureAdjust _dragFrom = new PictureAdjust();
    private bool _dragging;
    private bool _filling;
    private bool _changed;
    private bool _used;

    public PictureMaker(int width, int height, List<ExportedArt> exports, HashSet<string> wantedItems, PictureDesign? start = null)
    {
        Title = "Picture maker";
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        Width = 1260;
        Height = 820;
        MinWidth = 1100;
        MinHeight = 700;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;

        _width = width;
        _height = height;
        _exports = exports;
        _wanted = wantedItems;
        _scale = Math.Min(MostWidth / width, MostHeight / height);
        _view = new LayerView(width, height, _scale);

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(12);
        root.Background = Ui.Brush("PageBrush");
        Content = root;

        TextBlock help = new TextBlock();
        help.Text = "Drag to move    /    Scroll to resize    /    Shift + scroll to rotate";
        help.ToolTip = "Arrow keys nudge the selected layer. Delete removes it.";
        help.TextWrapping = TextWrapping.Wrap;
        help.Foreground = Ui.Brush("DimBrush");
        help.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(help, Dock.Top);
        root.Children.Add(help);

        root.Children.Add(BuildBottom());

        StackPanel side = new StackPanel();
        side.Width = 250;
        side.Margin = new Thickness(0, 0, 10, 0);
        DockPanel.SetDock(side, Dock.Left);
        Ui.Section(side, "Layers");
        BuildSide(side);
        WrapPanel steps = Ui.Buttons(side);
        _undoButton = Ui.Button(steps, "Undo", Undo, "Ctrl+Z");
        _redoButton = Ui.Button(steps, "Redo", Redo, "Ctrl+Y");
        root.Children.Add(side);

        ScrollViewer scroll = new ScrollViewer();
        scroll.Width = 290;
        scroll.Margin = new Thickness(10, 0, 0, 0);
        scroll.Background = Ui.Brush("PanelBrush");
        scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        StackPanel properties = new StackPanel();
        properties.Margin = new Thickness(10, 0, 10, 0);
        Ui.Section(properties, "Properties");
        properties.Children.Add(_details);
        _details.Margin = new Thickness(0, 0, 0, 10);
        scroll.Content = properties;
        DockPanel.SetDock(scroll, Dock.Right);
        root.Children.Add(scroll);

        _view.Cursor = Cursors.SizeAll;
        _view.MouseLeftButtonDown += StartDrag;
        _view.MouseMove += MoveDrag;
        _view.MouseLeftButtonUp += EndDrag;
        _view.MouseWheel += TurnWheel;
        Border frame = new Border();
        frame.BorderBrush = Ui.Brush("LineBrush");
        frame.BorderThickness = new Thickness(1);
        frame.HorizontalAlignment = HorizontalAlignment.Center;
        frame.VerticalAlignment = VerticalAlignment.Center;
        frame.Child = _view;
        DockPanel canvas = new DockPanel();
        StackPanel caption = new StackPanel();
        DockPanel.SetDock(caption, Dock.Top);
        canvas.Children.Add(caption);
        Ui.Section(caption, "Canvas    /    " + width + " x " + height);
        Viewbox view = new Viewbox();
        view.StretchDirection = StretchDirection.DownOnly;
        view.Child = frame;
        canvas.Children.Add(view);
        root.Children.Add(canvas);

        PreviewKeyDown += OnKey;
        Closing += delegate(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_changed && !_used && !Ui.Ask("Close without saving this picture?"))
            {
                e.Cancel = true;
            }
        };
        if (start != null)
        {
            _design = start;
        }
        Refresh(_design.Layers.Count - 1);
    }

    public string? ResultFile { get; private set; }

    public PictureDesign Design
    {
        get { return _design; }
    }

    public int SelectedLayer
    {
        get { return _list.SelectedIndex < 0 ? -1 : _design.Layers.Count - 1 - _list.SelectedIndex; }
    }

    private PictureLayer? Selected
    {
        get { return SelectedLayer >= 0 && SelectedLayer < _design.Layers.Count ? _design.Layers[SelectedLayer] : null; }
    }

    private DockPanel BuildBottom()
    {
        DockPanel bottom = new DockPanel();
        bottom.Margin = new Thickness(0, 10, 0, 0);
        bottom.LastChildFill = false;
        DockPanel.SetDock(bottom, Dock.Bottom);

        WrapPanel files = new WrapPanel();
        Ui.Button(files, "Open picture", OpenFromFile, "Opens a picture you saved here with its layers");
        Ui.Button(files, "Save as file", SaveAsFile, "Saves a PNG, with or without its layers");
        Ui.Button(files, "Start over", StartOver, "Removes everything. Undo brings it back");
        DockPanel.SetDock(files, Dock.Left);
        bottom.Children.Add(files);

        WrapPanel finish = new WrapPanel();
        Button cancel = Ui.Button(finish, "Cancel", Close);
        cancel.IsCancel = true;
        Ui.GoldButton(finish, "Use for this card", Use, "You can edit it again later");
        DockPanel.SetDock(finish, Dock.Right);
        bottom.Children.Add(finish);
        return bottom;
    }

    private void BuildSide(Panel side)
    {
        WrapPanel add = Ui.Buttons(side);
        Ui.GoldButton(add, "Add picture", AddFromPc, "A picture from your PC");
        if (_exports.Count > 0)
        {
            Ui.Button(add, "Add card art", AddArt, "Pictures you made with the game");
        }
        Ui.Button(add, "Add text", AddText, "Text in the store's font");

        _list.Height = 330;
        _list.Margin = new Thickness(0, 10, 0, 0);
        _list.Background = Ui.Brush("PanelBrush");
        _list.Foreground = Ui.Brush("TextBrush");
        _list.ToolTip = "The top one is in front";
        _list.SelectionChanged += delegate
        {
            if (!_filling)
            {
                ShowSelected();
            }
        };
        side.Children.Add(_list);

        System.Windows.Controls.Primitives.UniformGrid order = new System.Windows.Controls.Primitives.UniformGrid();
        order.Columns = 2;
        order.Margin = new Thickness(0, 8, 0, 0);
        side.Children.Add(order);
        Ui.Button(
            order,
            "Forward",
            delegate
            {
                MoveLayer(1);
            },
            "Draw it further in front"
        );
        Ui.Button(
            order,
            "Back",
            delegate
            {
                MoveLayer(-1);
            },
            "Draw it further back"
        );
        Ui.Button(order, "Copy", CopyLayer, "Ctrl+D");
        Ui.Button(order, "Remove", RemoveLayer, "Delete");
    }

    private void Remember(string change)
    {
        bool same = change.Length > 0 && change == _lastChange && (DateTime.UtcNow - _lastChangeAt).TotalSeconds < 1.5;
        _lastChange = change;
        _lastChangeAt = DateTime.UtcNow;
        if (same)
        {
            return;
        }

        _undo.Add(_design.Copy());
        if (_undo.Count > MostUndo)
        {
            _undo.RemoveAt(0);
        }
        _redo.Clear();
        _changed = true;
        ShowSteps();
    }

    private void ShowSteps()
    {
        _undoButton.IsEnabled = _undo.Count > 0;
        _redoButton.IsEnabled = _redo.Count > 0;
    }

    public void Undo()
    {
        Step(_undo, _redo);
    }

    public void Redo()
    {
        Step(_redo, _undo);
    }

    private void Step(List<PictureDesign> from, List<PictureDesign> to)
    {
        if (from.Count == 0)
        {
            return;
        }

        int selected = SelectedLayer;
        to.Add(_design);
        _design = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        _lastChange = "";
        Refresh(Math.Min(selected < 0 ? 0 : selected, _design.Layers.Count - 1));
    }

    private void Refresh(int selected)
    {
        _filling = true;
        _list.Items.Clear();
        for (int i = _design.Layers.Count - 1; i >= 0; i--)
        {
            _list.Items.Add(_design.Layers[i].Label);
        }
        _list.SelectedIndex = selected < 0 ? -1 : _design.Layers.Count - 1 - selected;
        _filling = false;
        _view.Design = _design;
        ShowSteps();
        ShowSelected();
    }

    private void RenameSelected()
    {
        int index = _list.SelectedIndex;
        if (index >= 0 && Selected != null)
        {
            _filling = true;
            _list.Items[index] = Selected.Label;
            _list.SelectedIndex = index;
            _filling = false;
        }
    }

    private void PickBackground(string background)
    {
        if (background == PictureDesign.PictureBackground && _design.BackgroundPicture == null)
        {
            ChangeBackgroundPicture();
            if (_design.BackgroundPicture == null)
            {
                Dispatcher.BeginInvoke(ShowSelected);
            }
            return;
        }

        SetBackground(background, _design.BackgroundPicture);
    }

    private void ChangeBackgroundPicture()
    {
        string? file = MainWindow.AskForPicture();
        PictureLayer? picture = file == null ? null : ReadPicture(file, Path.GetFileNameWithoutExtension(file));
        if (picture != null)
        {
            SetBackground(PictureDesign.PictureBackground, picture);
        }
    }

    public void SetBackground(string background, PictureLayer? picture)
    {
        Remember("");
        _design.Background = background;
        _design.BackgroundPicture = picture;
        Dispatcher.BeginInvoke(ShowSelected);
        _view.InvalidateVisual();
    }
}
