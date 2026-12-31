using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace ExpansionStore.App.Windows;

public class StorePreview : Grid
{
    private const string Site = "https://expansion-store.preview/";
    public const string NoFolder = "No SPT folder connected.\n\nPress 'SPT folder' in the sidebar.";
    private const double GameWidth = 1920;
    private const double CloserWidth = 1180;

    private readonly WebView2 _browser = new WebView2();
    private readonly TextBlock _problem = new TextBlock();
    private readonly Dictionary<string, string> _pictures = new Dictionary<string, string>();

    private SptInstall? _install;
    private string? _waiting;
    private bool _started;
    private bool _ready;
    private bool _closer;

    public StorePreview()
    {
        _browser.DefaultBackgroundColor = System.Drawing.Color.FromArgb(0, 0, 0);
        _browser.Visibility = Visibility.Hidden;
        Children.Add(_browser);

        _problem.SetResourceReference(TextBlock.ForegroundProperty, "DimBrush");
        _problem.TextWrapping = TextWrapping.Wrap;
        _problem.Margin = new Thickness(30);
        _problem.FontSize = 15;
        _problem.Text = NoFolder;
        Children.Add(_problem);
        SizeChanged += delegate
        {
            FitZoom();
        };
    }

    public event Action<JsonObject>? Received;

    public bool ShowsStore
    {
        get { return _browser.Visibility == Visibility.Visible; }
    }

    public bool IsReady
    {
        get { return _ready; }
    }

    public string Problem
    {
        get { return _problem.Text; }
    }

    public bool Closer
    {
        get { return _closer; }
        set
        {
            _closer = value;
            FitZoom();
        }
    }

    public async Task Start(SptInstall install)
    {
        _install = install;
        _problem.Text = "Loading the store page...";
        if (_started)
        {
            if (_ready)
            {
                _ready = false;
                _browser.Reload();
            }
            return;
        }
        _started = true;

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
            ShowProblem("The store preview couldn't start: " + error.Message + "\n\nIt needs Microsoft Edge WebView2.");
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
        core.NewWindowRequested += delegate(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
        };
        core.NavigationStarting += delegate(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            if (!e.Uri.StartsWith(Site, StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
            }
        };
        core.WebMessageReceived += OnMessage;
        FitZoom();
        core.Navigate(Site);
    }

    public void ShowProblem(string text)
    {
        _waiting = null;
        _browser.Visibility = Visibility.Hidden;
        _problem.Visibility = Visibility.Visible;
        _problem.Text = text;
    }

    public void ShowPage(JsonObject state, List<ImageRef> pictures)
    {
        foreach (ImageRef picture in pictures)
        {
            if (picture.File != null && picture.Id.Length > 0)
            {
                _pictures[picture.Id] = picture.File;
            }
        }

        _waiting = state.ToJsonString();
        SendWaiting();
    }

    private void SendWaiting()
    {
        if (!_ready || _waiting == null)
        {
            return;
        }

        _browser.CoreWebView2.PostWebMessageAsJson(_waiting);
        _waiting = null;
        _problem.Visibility = Visibility.Collapsed;
        _browser.Visibility = Visibility.Visible;
    }

    public async Task<string> Run(string script)
    {
        return await _browser.CoreWebView2.ExecuteScriptAsync(script);
    }

    public async Task Capture(string path)
    {
        using FileStream stream = File.Create(path);
        await _browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, stream);
    }

    private void FitZoom()
    {
        if (_browser.CoreWebView2 != null && ActualWidth > 0)
        {
            _browser.ZoomFactor = Math.Clamp(ActualWidth / (_closer ? CloserWidth : GameWidth), 0.25, 2);
        }
    }

    private void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!e.Source.StartsWith(Site, StringComparison.OrdinalIgnoreCase) || JsonNode.Parse(e.WebMessageAsJson) is not JsonObject message)
        {
            return;
        }

        if (ItemTrees.Text(message, "type") == "ready")
        {
            _ready = true;
            SendWaiting();
        }

        Received?.Invoke(message);
    }

    private void OnRequest(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        CoreWebView2Environment environment = _browser.CoreWebView2.Environment;
        Uri address = new Uri(e.Request.Uri);
        if (address.Scheme == "data" || address.Scheme == "blob")
        {
            return;
        }

        string path = Uri.UnescapeDataString(address.AbsolutePath);
        Stream? content = e.Request.Uri.StartsWith(Site, StringComparison.OrdinalIgnoreCase) ? OpenFile(path) : null;
        if (content == null)
        {
            e.Response = environment.CreateWebResourceResponse(null, 404, "Not found", "");
            return;
        }

        string type = path == "/" ? "text/html; charset=utf-8" : TypeOf(path);
        e.Response = environment.CreateWebResourceResponse(content, 200, "OK", "Content-Type: " + type + "\r\nCache-Control: no-cache");
    }

    private Stream? OpenFile(string path)
    {
        if (path == "/")
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream("preview.html");
        }
        if (path == "/preview.js" || path == "/preview.css")
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(path.Substring(1));
        }
        if (_install == null)
        {
            return null;
        }

        string? file = null;
        if (path.StartsWith("/files/shop/", StringComparison.Ordinal))
        {
            string id = Path.GetFileNameWithoutExtension(path);
            file = _pictures.TryGetValue(id, out string? own) && File.Exists(own) ? own : _install.FindStoreImage(path);
        }
        else if (path.StartsWith("/ExpansionStore.Server/", StringComparison.Ordinal))
        {
            string root = Path.GetFullPath(_install.WebFolder) + Path.DirectorySeparatorChar;
            string wanted = Path.GetFullPath(Path.Combine(root, path.Substring("/ExpansionStore.Server/".Length)));
            file = wanted.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? wanted : null;
        }

        return file != null && File.Exists(file) ? new MemoryStream(File.ReadAllBytes(file)) : null;
    }

    private static string TypeOf(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".css":
                return "text/css; charset=utf-8";
            case ".js":
                return "text/javascript; charset=utf-8";
            case ".webp":
                return "image/webp";
            case ".png":
                return "image/png";
            case ".jpg":
                return "image/jpeg";
            case ".webm":
                return "video/webm";
            case ".wav":
                return "audio/wav";
            case ".woff":
                return "font/woff";
            default:
                return "application/octet-stream";
        }
    }
}
