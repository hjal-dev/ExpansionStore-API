using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class StudioPanel : Border
{
    private readonly StudioLink _link;
    private readonly TextBlock _note = new TextBlock();
    private readonly ProgressBar _progress = new ProgressBar();
    private readonly StackPanel _options = new StackPanel();
    private readonly Button _make;
    private readonly Button _pose;
    private readonly Button _cancel;
    private readonly DispatcherTimer _timer = new DispatcherTimer();

    private List<LibraryEntry> _selected = new List<LibraryEntry>();
    private StudioState? _state;
    private string _result = "";

    public StudioPanel(StudioLink link)
    {
        _link = link;
        BorderBrush = Ui.Brush("LineBrush");
        BorderThickness = new Thickness(0, 1, 0, 0);
        Padding = new Thickness(10);

        StackPanel panel = new StackPanel();
        Child = panel;
        _note.TextWrapping = TextWrapping.Wrap;
        _note.Foreground = Ui.Brush("DimBrush");
        panel.Children.Add(_note);
        _progress.Height = 6;
        _progress.Margin = new Thickness(0, 8, 0, 0);
        _progress.Foreground = Ui.Brush("GoldBrush");
        panel.Children.Add(_progress);
        panel.Children.Add(_options);
        WrapPanel buttons = Ui.Buttons(panel);
        _make = Ui.GoldButton(buttons, "Make picture", Make, "Makes a picture with a transparent background");
        _pose = Ui.Button(buttons, "Pose", Pose, "Adjust pose, lighting and background");
        _cancel = Ui.Button(buttons, "Cancel", Cancel);

        Ui.Button(buttons, "Open folder", OpenFolder, "The pictures as PNG files");
        DrawOptions();

        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += delegate
        {
            Look();
        };
    }

    public event Action<Dictionary<string, string>>? PicturesMade;

    public event Action? Changed;

    public bool GameReady
    {
        get { return _state != null && _state.Problem.Length == 0; }
    }

    public string Note
    {
        get { return _note.Text; }
    }

    public bool CanMake
    {
        get { return _make.IsEnabled; }
    }

    public bool CanPose
    {
        get { return _pose.IsEnabled; }
    }

    public void Start()
    {
        _timer.Start();
        Look();
    }

    public void Stop()
    {
        _timer.Stop();
        try
        {
            _link.Close();
        }
        catch (IOException) { }
    }

    public void Select(List<LibraryEntry> entries)
    {
        _selected = new List<LibraryEntry>();
        foreach (LibraryEntry entry in entries)
        {
            if (StudioLink.CanDraw(entry))
            {
                _selected.Add(entry);
            }
        }
        if (!_link.Waiting)
        {
            _result = "";
        }
        DrawOptions();
        Draw();
    }

    public void Make()
    {
        if (_selected.Count == 0)
        {
            return;
        }

        try
        {
            _link.Ask(
                _selected,
                PictureOptions.Size.Width,
                PictureOptions.Size.Height,
                PictureOptions.Scale / 100.0,
                PictureOptions.ShowFor
            );
            _result = "";
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            _result = "Couldn't ask the game: " + error.Message;
        }
        Draw();
    }

    public PoseWindow? MakePoseWindow()
    {
        if (!CanPose || _state == null)
        {
            return null;
        }

        LibraryEntry entry = _selected[0];
        PoseWindow window = new PoseWindow(
            entry,
            _link.Describe(entry, PictureOptions.ShowFor(entry)),
            _state.Port,
            _state.Token,
            Path.Combine(_link.Folder, "spins")
        );
        window.PictureMade += delegate(string file)
        {
            Dictionary<string, string> made = new Dictionary<string, string>();
            made[entry.Id] = file;
            PicturesMade?.Invoke(made);
        };
        return window;
    }

    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(_link.Folder);
            ProcessStartInfo start = new ProcessStartInfo(_link.Folder);
            start.UseShellExecute = true;
            Process.Start(start);
        }
        catch (Exception error) when (error is IOException || error is System.ComponentModel.Win32Exception)
        {
            Ui.Warn("Couldn't open the folder: " + error.Message);
        }
    }

    private void DrawOptions()
    {
        _options.Children.Clear();
        _options.Margin = new Thickness(0, 8, 0, 0);
        PictureOptions.AddSizes(_options, DrawOptions);
        if (PictureOptions.Size.Width > 0)
        {
            AddScale();
        }

        HashSet<string> added = new HashSet<string>();
        foreach (LibraryEntry entry in _selected)
        {
            if (StudioLink.IsDressed(entry) && added.Add(entry.Type))
            {
                PictureOptions.AddShow(_options, entry, delegate { });
            }
        }
    }

    private void AddScale()
    {
        TextBlock text = new TextBlock();
        text.Text = "Fills " + PictureOptions.Scale + "% of the picture";
        text.Foreground = Ui.Brush("DimBrush");
        text.Margin = new Thickness(0, 8, 0, 0);
        _options.Children.Add(text);
        Slider slider = new Slider();
        slider.Minimum = PictureOptions.SmallestScale;
        slider.Maximum = PictureOptions.BiggestScale;
        slider.Value = PictureOptions.Scale;
        slider.ToolTip = "Above 100% the edges of the item are cut off";
        slider.ValueChanged += delegate
        {
            PictureOptions.Scale = (int)Math.Round(slider.Value);
            text.Text = "Fills " + PictureOptions.Scale + "% of the picture";
        };
        _options.Children.Add(slider);
    }

    private void Pose()
    {
        PoseWindow? window = MakePoseWindow();
        if (window != null)
        {
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
            DrawOptions();
        }
    }

    public void Look()
    {
        try
        {
            _link.Ping();
            _state = _link.ReadState();
            Dictionary<string, string> made = _link.TakeNewPictures();
            if (made.Count > 0)
            {
                PicturesMade?.Invoke(made);
            }
            if (_state != null && _link.IsFinished(_state))
            {
                _link.Finish();
                _result = ResultOf(_state);
            }
        }
        catch (Exception error)
            when (error is IOException || error is UnauthorizedAccessException || error is System.Text.Json.JsonException)
        {
            return;
        }
        Draw();
    }

    private void Cancel()
    {
        try
        {
            _link.Cancel();
            _result = "Cancelled.";
        }
        catch (IOException error)
        {
            _result = "Couldn't cancel: " + error.Message;
        }
        Draw();
    }

    private static string ResultOf(StudioState state)
    {
        int made = state.Done - state.Failed.Count;
        string text = made == 1 ? "1 picture made." : made + " pictures made.";
        if (state.Failed.Count == 0)
        {
            return text;
        }

        foreach (KeyValuePair<string, string> failed in state.Failed)
        {
            return text + " " + state.Failed.Count + " failed, the first because: " + failed.Value;
        }
        return text;
    }

    private void Draw()
    {
        DrawButtons();
        DrawNote();
        Changed?.Invoke();
    }

    private void DrawButtons()
    {
        bool waiting = _link.Waiting;
        bool mine = _state != null && _link.IsMine(_state);
        _make.Content = _selected.Count > 1 ? "Make " + _selected.Count + " pictures" : "Make picture";
        _make.IsEnabled = GameReady && !waiting && _selected.Count > 0;
        _pose.IsEnabled = GameReady && !waiting && _state!.Port > 0 && _selected.Count == 1 && StudioLink.CanPose(_selected[0]);
        _cancel.Visibility = waiting ? Visibility.Visible : Visibility.Collapsed;
        _progress.Visibility = waiting ? Visibility.Visible : Visibility.Collapsed;
        _progress.Maximum = mine ? Math.Max(1, _state!.Total) : 1;
        _progress.Value = mine ? _state!.Done : 0;
    }

    private void DrawNote()
    {
        bool waiting = _link.Waiting;
        bool mine = _state != null && _link.IsMine(_state);
        if (_state == null)
        {
            _note.Text = "Start SPT with Card Art and stay at the main menu.";
        }
        else if (_state.Problem.Length > 0)
        {
            _note.Text = _state.Problem;
        }
        else if (waiting)
        {
            _note.Text = mine ? "Picture " + Math.Min(_state.Done + 1, _state.Total) + " of " + _state.Total + "..." : "Asking the game...";
        }
        else if (_result.Length > 0)
        {
            _note.Text = _result;
        }
        else
        {
            _note.Text =
                _selected.Count > 0 ? "The game is ready." : "The game is ready. Select items, builds, kits, clothing or hideout styles.";
        }
    }
}
