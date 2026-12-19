using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ExpansionStore.App.Windows;

public class MovingWindow : Window
{
    private const string Site = "https://expansion-store.moving/";
    private const double BiggestStage = 460;
    private const double LongestSeconds = 6;
    private const double UsualSeconds = 4;
    private const double ShortestSeconds = 0.2;
    private const int MostFrames = 72;
    private const double MostPixels = 20_000_000;
    private const double SmallCardSide = 700;
    private const double WideCardSide = 1065;
    private const double Quality = 0.82;

    private readonly string _file;
    private readonly int _cardWidth;
    private readonly int _cardHeight;
    private readonly WebView2 _browser = new WebView2();
    private readonly TextBlock _note = new TextBlock();
    private readonly TextBlock _startText = new TextBlock();
    private readonly TextBlock _lengthText = new TextBlock();
    private readonly Slider _start = new Slider();
    private readonly Slider _length = new Slider();
    private readonly Button _make;
    private readonly List<byte[]> _frames = new List<byte[]>();

    private double _seconds;
    private double _used;
    private bool _whole;
    private int _perSecond = 12;
    private int _width;
    private int _height;
    private int _count;
    private bool _making;
    private bool _useStill;
    private bool _filling;

    public MovingWindow(string file, int cardWidth, int cardHeight, bool useStill)
    {
        _file = file;
        _cardWidth = cardWidth;
        _cardHeight = cardHeight;
        _useStill = useStill;
        Title = "Moving picture: " + Path.GetFileName(file);
        Icon = Ui.AppIcon();
        SetResourceReference(FontFamilyProperty, "DisplayFont");
        FontSize = 15;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Ui.Brush("PageBrush");
        Foreground = Ui.Brush("TextBrush");
        ShowInTaskbar = false;

        StackPanel root = new StackPanel();
        root.Margin = new Thickness(12);
        root.Width = BiggestStage + 60;
        Content = root;

        double scale = Math.Min(BiggestStage / cardWidth, BiggestStage / cardHeight);
        _browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(17, 16, 23);
        _browser.Width = Math.Round(cardWidth * scale);
        _browser.Height = Math.Round(cardHeight * scale);
        root.Children.Add(_browser);

        AddSlider(root, _startText, _start);
        AddSlider(root, _lengthText, _length);

        Grid pair = Ui.Pair(root);
        Ui.Choice(
            Ui.Side(pair, false),
            "Smoothness",
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("8", "Light (8 fps)"),
                new KeyValuePair<string, string>("12", "Normal (12 fps)"),
                new KeyValuePair<string, string>("20", "Smooth (20 fps)"),
            },
            "12",
            delegate(string picked)
            {
                _perSecond = int.Parse(picked, CultureInfo.InvariantCulture);
                ShowSettings();
            }
        );
        Ui.Choice(
            Ui.Side(pair, true),
            "Fit",
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("fill", "Fill the card"),
                new KeyValuePair<string, string>("whole", "Show all of it"),
            },
            "fill",
            delegate(string picked)
            {
                _whole = picked == "whole";
                ShowSettings();
            }
        );

        Ui.Toggle(
            root,
            "Use the first frame as the card's picture",
            useStill,
            delegate(bool on)
            {
                _useStill = on;
            },
            "The card shows this while nothing moves, so it starts without a jump"
        );

        WrapPanel buttons = Ui.Buttons(root);
        _make = Ui.GoldButton(buttons, "Use on card", Make);
        _make.IsEnabled = false;
        Ui.Button(buttons, "Cancel", Close);

        _note.Text = "Loading...";
        _note.Foreground = Ui.Brush("DimBrush");
        _note.TextWrapping = TextWrapping.Wrap;
        _note.Margin = new Thickness(0, 10, 0, 0);
        root.Children.Add(_note);

        Loaded += async delegate
        {
            await Open();
        };
        Closed += delegate
        {
            _browser.Dispose();
        };
    }

    public event Action? Made;

    public ImageRef? Result { get; private set; }

    public string? Still { get; private set; }

    public bool CanMake
    {
        get { return _make.IsEnabled; }
    }

    public string Note
    {
        get { return _note.Text; }
    }

    private void AddSlider(Panel into, TextBlock label, Slider slider)
    {
        label.Text = " ";
        label.Foreground = Ui.Brush("DimBrush");
        label.Margin = new Thickness(0, 10, 0, 2);
        into.Children.Add(label);
        slider.IsEnabled = false;
        slider.ValueChanged += delegate
        {
            if (!_filling)
            {
                ShowSettings();
            }
        };
        into.Children.Add(slider);
    }

    private async Task Open()
    {
        try
        {
            CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions();
            options.AreBrowserExtensionsEnabled = false;
            string data = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ExpansionStoreAPI",
                "Browser"
            );
            CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, data, options);
            await _browser.EnsureCoreWebView2Async(environment);
        }
        catch (Exception error)
        {
            _note.Text = "This needs Microsoft Edge WebView2, which comes with Windows 11: " + error.Message;
            return;
        }

        CoreWebView2 core = _browser.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnRequest;
        core.WebMessageReceived += OnMessage;
        core.Navigate(Site);
    }

    private void OnRequest(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        Uri address = new Uri(e.Request.Uri);
        if (address.Scheme == "data" || address.Scheme == "blob")
        {
            return;
        }

        Stream? content = null;
        string type = "application/octet-stream";
        if (e.Request.Uri.StartsWith(Site, StringComparison.OrdinalIgnoreCase))
        {
            if (address.AbsolutePath == "/")
            {
                content = Assembly.GetExecutingAssembly().GetManifestResourceStream("moving.html");
                type = "text/html; charset=utf-8";
            }
            else if (address.AbsolutePath == "/moving.js")
            {
                content = Assembly.GetExecutingAssembly().GetManifestResourceStream("moving.js");
                type = "text/javascript; charset=utf-8";
            }
            else if (address.AbsolutePath == "/source")
            {
                content = OpenSource();
            }
        }

        CoreWebView2Environment environment = _browser.CoreWebView2.Environment;
        if (content == null)
        {
            e.Response = environment.CreateWebResourceResponse(null, 404, "Not found", "");
            return;
        }
        e.Response = environment.CreateWebResourceResponse(content, 200, "OK", "Content-Type: " + type + "\r\nCache-Control: no-store");
    }

    private Stream? OpenSource()
    {
        try
        {
            return new FileStream(_file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string MimeOf(string file)
    {
        switch (Path.GetExtension(file).ToLowerInvariant())
        {
            case ".gif":
                return "image/gif";
            case ".webp":
                return "image/webp";
            case ".png":
            case ".apng":
                return "image/png";
            case ".webm":
                return "video/webm";
            default:
                return "video/mp4";
        }
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(Site, StringComparison.OrdinalIgnoreCase) || JsonNode.Parse(e.WebMessageAsJson) is not JsonObject message)
        {
            return;
        }

        switch (ItemTrees.Text(message, "type"))
        {
            case "ready":
                JsonObject load = new JsonObject();
                load["type"] = "load";
                load["mime"] = MimeOf(_file);
                Send(load);
                break;
            case "loaded":
                OnLoaded(message["seconds"]!.GetValue<double>());
                break;
            case "still":
                Directory.CreateDirectory(ImageTool.WorkFolder);
                Still = Path.Combine(ImageTool.WorkFolder, "still-" + Ids.NewId() + ".png");
                File.WriteAllBytes(Still, Convert.FromBase64String(ItemTrees.Text(message, "data")));
                break;
            case "frame":
                _frames.Add(Convert.FromBase64String(ItemTrees.Text(message, "data")));
                _note.Text = "Making it... " + _frames.Count + " of " + _count;
                break;
            case "made":
                OnMade();
                break;
            case "problem":
                Fail(ItemTrees.Text(message, "text"));
                break;
        }
    }

    private void Fail(string reason)
    {
        _making = false;
        _make.IsEnabled = _seconds > 0;
        _note.Text = "That didn't work: " + reason + ".";
    }

    private void Send(JsonObject message)
    {
        _browser.CoreWebView2.PostWebMessageAsJson(message.ToJsonString());
    }

    private void OnLoaded(double seconds)
    {
        _seconds = seconds;
        _filling = true;
        _start.Maximum = Math.Max(0, seconds - ShortestSeconds);
        _length.Minimum = Math.Min(ShortestSeconds, seconds);
        _length.Maximum = Math.Min(LongestSeconds, seconds);
        _length.Value = Math.Min(UsualSeconds, seconds);
        _start.IsEnabled = seconds > ShortestSeconds * 2;
        _length.IsEnabled = seconds > ShortestSeconds * 2;
        _filling = false;
        _make.IsEnabled = true;
        ShowSettings();
    }

    private void ShowSettings()
    {
        if (_seconds <= 0 || _making)
        {
            return;
        }

        _used = Math.Min(_length.Value, _seconds - _start.Value);
        _startText.Text = "Starts at " + _start.Value.ToString("0.0", CultureInfo.InvariantCulture) + " seconds";
        _lengthText.Text = "Length: " + _used.ToString("0.0", CultureInfo.InvariantCulture) + " seconds";
        _count = Math.Clamp((int)Math.Round(_used * _perSecond), 2, MostFrames);

        double longest = _cardWidth > _cardHeight ? WideCardSide : SmallCardSide;
        double shrink = Math.Min(1, longest / Math.Max(_cardWidth, _cardHeight));
        double pixels = _cardWidth * shrink * _cardHeight * shrink * _count;
        if (pixels > MostPixels)
        {
            shrink *= Math.Sqrt(MostPixels / pixels);
        }
        _width = (int)Math.Round(_cardWidth * shrink);
        _height = (int)Math.Round(_cardHeight * shrink);
        double megabytes = _width * (double)_height * 4 * _count / 1048576;
        _note.Text =
            _count
            + " frames of "
            + _width
            + " x "
            + _height
            + ". Takes about "
            + Math.Round(megabytes)
            + " MB of memory in the store once it plays.";

        JsonObject message = new JsonObject();
        message["type"] = "settings";
        message["width"] = _width;
        message["height"] = _height;
        message["start"] = _start.Value;
        message["length"] = _used;
        message["whole"] = _whole;
        Send(message);
    }

    public void Make()
    {
        ShowSettings();
        _making = true;
        _make.IsEnabled = false;
        _frames.Clear();
        Still = null;
        JsonObject message = new JsonObject();
        message["type"] = "make";
        message["frames"] = _count;
        message["width"] = _width;
        message["height"] = _height;
        message["quality"] = Quality;
        if (_useStill)
        {
            message["stillWidth"] = _cardWidth;
            message["stillHeight"] = _cardHeight;
        }
        Send(message);
    }

    private void OnMade()
    {
        try
        {
            byte[] content = MovingFile.BuildWebp(_frames, _width, _height, (int)Math.Round(_used * 1000 / _frames.Count));
            Directory.CreateDirectory(ImageTool.WorkFolder);
            string id = Ids.NewId();
            ImageRef image = new ImageRef();
            image.Url = "/files/shop/" + id + ".webp";
            image.File = Path.Combine(ImageTool.WorkFolder, id + ".webp");
            image.Pending = true;
            File.WriteAllBytes(image.File, content);
            Result = image;
        }
        catch (Exception error) when (error is IOException || error is InvalidDataException)
        {
            Fail(error.Message);
            return;
        }

        Made?.Invoke();
        if (System.Windows.Interop.ComponentDispatcher.IsThreadModal)
        {
            DialogResult = true;
        }
    }
}
