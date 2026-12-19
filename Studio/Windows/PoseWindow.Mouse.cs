using System.Windows;
using System.Windows.Input;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PoseWindow
{
    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        _from = e.GetPosition(_stage);
        _stage.CaptureMouse();
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (!_stage.IsMouseCaptured)
        {
            return;
        }

        Point now = e.GetPosition(_stage);
        double x = now.X - _from.X;
        double y = now.Y - _from.Y;
        _from = now;
        PoseView view = _view.Copy();
        if (e.RightButton == MouseButtonState.Pressed)
        {
            view.X += x / (_height / 2.0);
            view.Y -= y / (_height / 2.0);
        }
        else if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            view.Roll -= x * DegreesPerPixel;
        }
        else
        {
            view.Yaw -= x * DegreesPerPixel;
            view.Pitch -= y * DegreesPerPixel;
        }
        SetView(view);
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        _stage.ReleaseMouseCapture();
    }

    private void Wheel(object sender, MouseWheelEventArgs e)
    {
        PoseView view = _view.Copy();
        double zoom = Math.Clamp(view.Zoom * (e.Delta > 0 ? ZoomStep : 1 / ZoomStep), SmallestZoom, BiggestZoom);
        view.X *= zoom / view.Zoom;
        view.Y *= zoom / view.Zoom;
        view.Zoom = zoom;
        SetView(view);
    }
}
