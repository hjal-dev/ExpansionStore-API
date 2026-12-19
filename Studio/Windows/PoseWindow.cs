using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PoseWindow : Window
{
    private const int StageWidth = 880;
    private const int StageHeight = 560;
    private const double DegreesPerPixel = 0.5;
    private const double ZoomStep = 1.12;
    private const double SmallestZoom = 0.1;
    private const double BiggestZoom = 20;

    private const int SpinFrames = 36;
    private const int SpinFrameTime = 83;

    private static PoseView? _last;

    private readonly PoseLink _link = new PoseLink();
    private readonly int _port;
    private readonly string _token;
    private readonly JsonObject _item;
    private readonly Image _image = new Image();
    private readonly TextBlock _note = new TextBlock();
    private readonly TextBlock _speed = new TextBlock();
    private readonly Button _save;
    private readonly Button _spin;
    private readonly string _spins;
    private readonly List<PoseFrame> _turns = new List<PoseFrame>();
    private readonly Stopwatch _watch = new Stopwatch();
    private readonly Grid _stage = new Grid();
    private readonly LibraryEntry _entry;
    private readonly Slider _scale = new Slider();
    private readonly TextBlock _scaleText = new TextBlock();

    private PoseView _view = new PoseView();
    private Point _from;
    private bool _waiting;
    private bool _changed;
    private bool _ready;
    private bool _filling;
    private int _width;
    private int _height;
    private int _frames;
    private bool _spinning;
    private bool _skip;
    private bool _closed;

    public PoseWindow(LibraryEntry entry, JsonObject item, int port, string token, string spins)
    {
        Title = "Pose: " + entry.Name;
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;
        _item = item;
        _entry = entry;
        _view.Show = PictureOptions.ShowFor(entry);
        _port = port;
        _spins = spins;
        _token = token;

        DockPanel layout = new DockPanel();
        layout.Width = Math.Min(1280, SystemParameters.WorkArea.Width - 32);
        layout.Height = Math.Min(760, SystemParameters.WorkArea.Height - 64);
        Content = layout;

        DockPanel sidebar = new DockPanel();
        sidebar.Width = 366;
        sidebar.Background = Ui.Brush("PanelBrush");
        DockPanel.SetDock(sidebar, Dock.Right);
        layout.Children.Add(sidebar);
        WrapPanel buttons = new WrapPanel();
        buttons.Margin = new Thickness(16, 10, 0, 10);
        DockPanel.SetDock(buttons, Dock.Bottom);
        sidebar.Children.Add(buttons);
        ScrollViewer tools = new ScrollViewer();
        tools.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        StackPanel settings = new StackPanel();
        settings.Margin = new Thickness(16, 18, 12, 12);
        tools.Content = settings;
        sidebar.Children.Add(tools);
        Ui.Section(settings, "Output");

        DockPanel root = new DockPanel();
        root.Margin = new Thickness(16);
        layout.Children.Add(root);
        StackPanel top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);
        Ui.Section(top, "Pose");
        TextBlock name = new TextBlock();
        name.Text = entry.Name;
        name.FontSize = 21;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.Margin = new Thickness(0, 0, 0, 12);
        top.Children.Add(name);

        FitStage();
        ShowBackground();
        _stage.Cursor = Cursors.SizeAll;
        _stage.ClipToBounds = true;
        _stage.Children.Add(_image);
        _stage.MouseDown += StartDrag;
        _stage.MouseMove += Drag;
        _stage.MouseUp += EndDrag;
        _stage.MouseWheel += Wheel;

        TextBlock help = new TextBlock();
        help.Text = "Drag to rotate    /    Shift + drag to tilt    /    Right-drag to move    /    Scroll to zoom";
        help.Foreground = Ui.Brush("DimBrush");
        help.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(help, Dock.Bottom);
        root.Children.Add(help);

        StackPanel options = new StackPanel();
        settings.Children.Add(options);
        AddOptions(options);
        AddBackgrounds(settings);
        AddLighting(settings);
        _lighting.IsExpanded = true;
        _save = Ui.GoldButton(buttons, "Make picture", SavePicture, "Saves this view");
        _save.IsEnabled = false;
        _spin = Ui.Button(buttons, "Make spin", MakeSpin, "One full turn, for a moving picture");
        _spin.IsEnabled = false;
        WrapPanel angles = Ui.Buttons(top);
        Ui.Button(angles, "Reset", ResetView, "Back to the game's own angle");
        Ui.Button(angles, "Other side", TurnAround);
        Ui.Button(angles, "Last angle", UseLastAngle, "The angle of your last picture");

        _note.Text = "The game is loading the model...";
        _note.TextWrapping = TextWrapping.Wrap;
        _note.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(_note, Dock.Bottom);
        root.Children.Add(_note);
        _speed.Foreground = Ui.Brush("DimBrush");
        _speed.FontSize = 11;
        _speed.Text = " ";
        DockPanel.SetDock(_speed, Dock.Bottom);
        root.Children.Add(_speed);
        root.LastChildFill = true;
        root.Children.Add(_stage);

        _link.FrameCame += delegate(PoseFrame frame)
        {
            Dispatcher.BeginInvoke(() => OnFrame(frame));
        };
        _link.Saved += delegate(string file)
        {
            Dispatcher.BeginInvoke(() => OnSaved(file));
        };
        _link.NotSaved += delegate(string reason)
        {
            Dispatcher.BeginInvoke(() => OnNotSaved(reason));
        };
        _link.Failed += delegate(string problem)
        {
            Dispatcher.BeginInvoke(() => OnFailed(problem));
        };
        Loaded += delegate
        {
            Open();
        };
        Closed += delegate
        {
            _closed = true;
            _link.Dispose();
            SaveLighting();
        };
    }

    public event Action<string>? PictureMade;

    public string SpinFile { get; private set; } = "";

    private void AddOptions(Panel into)
    {
        TextBlock sizeLabel = new TextBlock();
        sizeLabel.Text = "Picture size";
        sizeLabel.HorizontalAlignment = HorizontalAlignment.Left;
        sizeLabel.Foreground = Ui.Brush("DimBrush");
        sizeLabel.VerticalAlignment = VerticalAlignment.Center;
        sizeLabel.Margin = new Thickness(0, 0, 8, 0);
        into.Children.Add(sizeLabel);
        ComboBox sizes = PictureOptions.AddSizes(
            into,
            delegate
            {
                FitStage();
                SetView(_view);
            }
        );
        sizes.HorizontalAlignment = HorizontalAlignment.Stretch;

        _scaleText.Foreground = Ui.Brush("DimBrush");
        _scaleText.VerticalAlignment = VerticalAlignment.Center;
        _scaleText.HorizontalAlignment = HorizontalAlignment.Left;
        _scaleText.Margin = new Thickness(0, 10, 0, 0);
        into.Children.Add(_scaleText);
        _scale.HorizontalAlignment = HorizontalAlignment.Stretch;
        _scale.VerticalAlignment = VerticalAlignment.Center;
        _scale.Minimum = Math.Log2(SmallestZoom);
        _scale.Maximum = Math.Log2(BiggestZoom);
        _scale.ToolTip = "How big the item is in the picture. Scrolling does the same";
        _scale.ValueChanged += delegate
        {
            if (!_filling)
            {
                PoseView view = _view.Copy();
                double zoom = Math.Pow(2, _scale.Value);
                view.X *= zoom / view.Zoom;
                view.Y *= zoom / view.Zoom;
                view.Zoom = zoom;
                SetView(view);
            }
        };
        into.Children.Add(_scale);
        ShowScale();

        if (StudioLink.IsDressed(_entry))
        {
            CheckBox show = PictureOptions.AddShow(
                into,
                _entry,
                delegate
                {
                    PoseView view = _view.Copy();
                    view.Show = PictureOptions.ShowFor(_entry);
                    SetView(view);
                }
            );
            show.Margin = new Thickness(0, 10, 0, 0);
            show.VerticalAlignment = VerticalAlignment.Center;
        }
    }

    private void FitStage()
    {
        PictureSize size = PictureOptions.Size;
        double shape = size.Width == 0 ? 1 : (double)size.Width / size.Height;
        double available = Math.Min(760, SystemParameters.WorkArea.Height - 64) - 200;
        double height = Math.Clamp(available, 160, StageHeight);
        double room = Math.Min(StageWidth, SystemParameters.WorkArea.Width - 430);
        _width = (int)Math.Round(Math.Min(Math.Max(160, room), height * shape));
        _height = (int)Math.Round(_width / shape);
        _stage.Width = _width;
        _stage.Height = _height;
    }

    private void ShowScale()
    {
        _filling = true;
        _scale.Value = Math.Log2(_view.Zoom);
        _scaleText.Text = "Scale " + Math.Round(_view.Zoom * 100) + "%";
        _filling = false;
    }

    public string Note
    {
        get { return _note.Text; }
    }

    public int Frames { get; private set; }

    public bool CanSave
    {
        get { return _save.IsEnabled; }
    }

    private void Open()
    {
        try
        {
            _link.Connect(_port, _token);
            _waiting = true;
            _link.Open(_item, _view, _width, _height);
            _changed = StudioLink.IsDressed(_entry);
        }
        catch (Exception error) when (error is SocketException || error is IOException)
        {
            OnFailed("Couldn't reach the game: " + error.Message);
        }
    }

    public void SetView(PoseView view)
    {
        view.Lighting = CardLighting.Current;
        _view = view;
        _changed = true;
        ShowScale();
        Push();
    }

    private void Push()
    {
        if (_ready && _changed && !_waiting && !_spinning)
        {
            _changed = false;
            _waiting = true;
            _link.Show(_view, _width, _height, StudioLink.IsDressed(_entry));
        }
    }

    public void SavePicture()
    {
        _last = _view.Copy();
        _save.IsEnabled = false;
        _note.Text = "Making the picture...";
        _link.Save(_view, PictureOptions.Size.Width, PictureOptions.Size.Height);
    }

    private void ResetView()
    {
        PoseView view = new PoseView();
        view.Show = _view.Show;
        SetView(view);
    }

    private void TurnAround()
    {
        PoseView view = _view.Copy();
        view.Yaw += 180;
        SetView(view);
    }

    private void UseLastAngle()
    {
        if (_last != null)
        {
            PoseView view = _last.Copy();
            view.Show = _view.Show;
            SetView(view);
        }
    }

    private void OnFrame(PoseFrame frame)
    {
        BitmapSource picture = BitmapSource.Create(
            frame.Width,
            frame.Height,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            frame.Pixels,
            frame.Width * 4
        );
        picture.Freeze();
        _image.Source = picture;
        Frames++;
        if (!_ready)
        {
            _ready = true;
            _save.IsEnabled = true;
            _spin.IsEnabled = true;
            _note.Text = "Ready.";
        }
        _waiting = false;
        if (_spinning)
        {
            TakeTurn(frame);
            return;
        }
        CountSpeed(frame.Milliseconds);
        Push();
    }

    private void CountSpeed(int milliseconds)
    {
        if (!_watch.IsRunning || _watch.ElapsedMilliseconds > 2500)
        {
            _watch.Restart();
            _frames = 0;
            return;
        }

        _frames++;
        if (_watch.ElapsedMilliseconds >= 1000)
        {
            double perSecond = _frames * 1000.0 / _watch.ElapsedMilliseconds;
            _speed.Text = Math.Round(perSecond) + " fps    /    " + milliseconds + " ms per frame";
            _watch.Restart();
            _frames = 0;
        }
    }

    private void OnSaved(string file)
    {
        string? problem = PutBackgroundIn(file);
        if (problem != null)
        {
            OnNotSaved(problem);
            return;
        }

        _save.IsEnabled = true;
        _note.Text = "Picture made.";
        PictureMade?.Invoke(file);
    }

    private void OnNotSaved(string reason)
    {
        _save.IsEnabled = true;
        _note.Text = reason;
    }

    private void OnFailed(string problem)
    {
        _note.Text = problem;
        _save.IsEnabled = false;
        _spin.IsEnabled = false;
        _spinning = false;
        _lighting.IsEnabled = true;
        _ready = false;
    }
}
