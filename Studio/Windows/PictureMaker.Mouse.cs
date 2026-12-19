using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PictureMaker
{
    private void OnKey(object sender, KeyEventArgs e)
    {
        bool control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (Keyboard.FocusedElement is TextBox)
        {
            return;
        }

        if (control && e.Key == Key.Z)
        {
            Undo();
        }
        else if (control && e.Key == Key.Y)
        {
            Redo();
        }
        else if (control && e.Key == Key.D)
        {
            CopyLayer();
        }
        else if (e.Key == Key.Delete)
        {
            RemoveLayer();
        }
        else if (Selected == null || Keyboard.FocusedElement is Slider || Keyboard.FocusedElement is ComboBox || !Nudge(e.Key))
        {
            return;
        }
        e.Handled = true;
    }

    private bool Nudge(Key key)
    {
        double x =
            key == Key.Left ? -1
            : key == Key.Right ? 1
            : 0;
        double y =
            key == Key.Up ? -1
            : key == Key.Down ? 1
            : 0;
        if (x == 0 && y == 0)
        {
            return false;
        }

        Remember("nudge");
        PictureAdjust adjust = Selected!.Adjust;
        Selected.Adjust = MakeAdjust(adjust.Zoom, adjust.X + x * 2 / _width, adjust.Y + y * 2 / _height);
        _view.InvalidateVisual();
        return true;
    }

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(_view);
        SelectAt(new Point(_dragStart.X / _scale, _dragStart.Y / _scale));
        _view.Focusable = true;
        _view.Focus();
        PictureLayer? layer = Selected;
        if (layer == null)
        {
            return;
        }

        _dragFrom = layer.Adjust;
        _dragging = true;
        _lastChange = "";
        _view.CaptureMouse();
    }

    public void SelectAt(Point point)
    {
        for (int i = _design.Layers.Count - 1; i >= 0; i--)
        {
            if (_design.Layers[i].Covers(point, _width, _height))
            {
                _list.SelectedIndex = _design.Layers.Count - 1 - i;
                return;
            }
        }
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        PictureLayer? layer = Selected;
        Point now = e.GetPosition(_view);
        if (!_dragging || layer == null || now == _dragStart)
        {
            return;
        }

        if (_lastChange != "drag")
        {
            Remember("drag");
        }
        double x = _dragFrom.X + (now.X - _dragStart.X) / _view.Width;
        double y = _dragFrom.Y + (now.Y - _dragStart.Y) / _view.Height;
        layer.Adjust = MakeAdjust(
            layer.Adjust.Zoom,
            Math.Abs(x * _view.Width) < SnapDistance ? 0 : x,
            Math.Abs(y * _view.Height) < SnapDistance ? 0 : y
        );
        _view.InvalidateVisual();
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        _dragging = false;
        _lastChange = "";
        _view.ReleaseMouseCapture();
    }

    private void TurnWheel(object sender, MouseWheelEventArgs e)
    {
        PictureLayer? layer = Selected;
        if (layer == null)
        {
            return;
        }

        double steps = e.Delta / 120.0;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            Remember("turn");
            double turn = layer.Rotation + steps * 5;
            layer.Rotation =
                turn > 180 ? turn - 360
                : turn < -180 ? turn + 360
                : turn;
        }
        else
        {
            Remember("size");
            Point mouse = e.GetPosition(_view);
            ZoomAt(layer, mouse.X / _view.Width - 0.5, mouse.Y / _view.Height - 0.5, Math.Pow(1.1, steps));
        }
        ShowSliders(layer);
        _view.InvalidateVisual();
        e.Handled = true;
    }

    private static void ZoomAt(PictureLayer layer, double x, double y, double change)
    {
        double zoom = Math.Clamp(layer.Adjust.Zoom * change, SmallestZoom, BiggestZoom);
        double ratio = zoom / layer.Adjust.Zoom;
        layer.Adjust = MakeAdjust(zoom, x + (layer.Adjust.X - x) * ratio, y + (layer.Adjust.Y - y) * ratio);
    }
}
