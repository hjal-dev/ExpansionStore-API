using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ExpansionStore.App.Windows;

public class GuideStep
{
    public string Title { get; set; } = "";
    public Func<string> Text { get; set; } =
        delegate
        {
            return "";
        };
    public FrameworkElement? Where { get; set; }
    public Func<bool>? Done { get; set; }
    public string ActionName { get; set; } = "";
    public Action? Act { get; set; }
}

public class GoldFrame : Adorner
{
    public GoldFrame(UIElement around)
        : base(around)
    {
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext drawing)
    {
        Pen pen = new Pen(Ui.Brush("GoldBrush"), 3);
        Size size = AdornedElement.RenderSize;
        drawing.DrawRectangle(null, pen, new Rect(1.5, 1.5, Math.Max(0, size.Width - 3), Math.Max(0, size.Height - 3)));
    }
}

public class GuideBar : Border
{
    private readonly List<GuideStep> _steps = new List<GuideStep>();
    private readonly StackPanel _dots = new StackPanel();
    private readonly TextBlock _title = new TextBlock();
    private readonly TextBlock _text = new TextBlock();
    private readonly TextBlock _done = new TextBlock();
    private readonly Button _act = new Button();
    private readonly Button _back = new Button();
    private readonly Button _next = new Button();
    private readonly Button _close = new Button();
    private GoldFrame? _frame;

    public GuideBar()
    {
        Visibility = Visibility.Collapsed;
        Background = Ui.Brush("PickedBrush");
        BorderBrush = Ui.Brush("GoldBrush");
        BorderThickness = new Thickness(0, 0, 0, 2);
        Padding = new Thickness(12, 8, 12, 8);

        DockPanel root = new DockPanel();
        Child = root;

        StackPanel buttons = new StackPanel();
        buttons.Orientation = Orientation.Horizontal;
        buttons.VerticalAlignment = VerticalAlignment.Center;
        buttons.Margin = new Thickness(12, 0, 0, 0);
        _done.Text = "Done";
        _done.Foreground = Ui.Brush("GoldBrush");
        _done.FontSize = 15;
        _done.VerticalAlignment = VerticalAlignment.Center;
        _done.Margin = new Thickness(0, 0, 18, 0);
        buttons.Children.Add(_done);
        AddButton(
            buttons,
            _act,
            delegate
            {
                _steps[Step].Act?.Invoke();
            }
        );
        AddButton(
            buttons,
            _back,
            delegate
            {
                GoTo(Step - 1);
            }
        );
        AddButton(buttons, _next, GoNext);
        AddButton(buttons, _close, Close);
        _back.Content = "Back";
        _close.Content = "Close guide";
        _close.ToolTip = "The Guide button opens it again";
        _next.Style = (Style)Application.Current.FindResource("GoldButton");
        DockPanel.SetDock(buttons, Dock.Right);
        root.Children.Add(buttons);

        StackPanel texts = new StackPanel();
        _dots.Orientation = Orientation.Horizontal;
        _dots.Margin = new Thickness(0, 0, 0, 8);
        texts.Children.Add(_dots);
        _title.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        _title.FontSize = 19;
        texts.Children.Add(_title);
        _text.FontSize = 14;
        _text.TextWrapping = TextWrapping.Wrap;
        _text.MaxWidth = 1000;
        _text.HorizontalAlignment = HorizontalAlignment.Left;
        _text.Margin = new Thickness(0, 3, 0, 0);
        texts.Children.Add(_text);
        root.Children.Add(texts);
    }

    public event Action<int>? Moved;
    public event Action? Closed;

    public int Step { get; private set; }

    public int StepCount
    {
        get { return _steps.Count; }
    }

    public bool IsOpen
    {
        get { return Visibility == Visibility.Visible; }
    }

    public void Add(GuideStep step)
    {
        _steps.Add(step);
    }

    public void Open(int step)
    {
        Visibility = Visibility.Visible;
        GoTo(step);
    }

    public void GoTo(int step)
    {
        Step = Math.Clamp(step, 0, _steps.Count - 1);
        ShowFrame(_steps[Step].Where);
        Refresh();
        Moved?.Invoke(Step);
    }

    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        GuideStep step = _steps[Step];
        _title.Text = step.Title;
        _text.Text = step.Text();
        _done.Visibility = step.Done != null && step.Done() ? Visibility.Visible : Visibility.Collapsed;
        _act.Content = step.ActionName;
        _act.Visibility = step.Act == null ? Visibility.Collapsed : Visibility.Visible;
        _back.IsEnabled = Step > 0;
        _next.Content = Step == _steps.Count - 1 ? "Finish" : "Next";

        _dots.Children.Clear();
        for (int i = 0; i < _steps.Count; i++)
        {
            Border dot = new Border();
            dot.Width = 34;
            dot.Height = 4;
            dot.Margin = new Thickness(0, 0, 5, 0);
            dot.Background = i <= Step ? Ui.Brush("GoldBrush") : Ui.Brush("DimBrush");
            _dots.Children.Add(dot);
        }
    }

    public void Close()
    {
        Visibility = Visibility.Collapsed;
        ShowFrame(null);
        Closed?.Invoke();
    }

    private void GoNext()
    {
        if (Step == _steps.Count - 1)
        {
            Close();
        }
        else
        {
            GoTo(Step + 1);
        }
    }

    private void ShowFrame(FrameworkElement? around)
    {
        if (_frame != null)
        {
            AdornerLayer.GetAdornerLayer(_frame.AdornedElement)?.Remove(_frame);
            _frame = null;
        }
        if (around == null)
        {
            return;
        }

        AdornerLayer? layer = AdornerLayer.GetAdornerLayer(around);
        if (layer != null)
        {
            _frame = new GoldFrame(around);
            layer.Add(_frame);
        }
    }

    private static void AddButton(Panel into, Button button, Action click)
    {
        button.Margin = new Thickness(0, 0, 8, 0);
        button.Click += delegate
        {
            click();
        };
        into.Children.Add(button);
    }
}
