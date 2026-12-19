using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class ProjectTree
{
    private void OnMove(object sender, MouseEventArgs e)
    {
        if (_dragging == null)
        {
            return;
        }

        Point point = e.GetPosition(this);
        if (!_moving && Math.Abs(point.Y - _start.Y) < 6)
        {
            return;
        }
        if (_dragging.Tab.IsPlacement && _dragging.Offer == null)
        {
            return;
        }

        _moving = true;
        _dragging.Box.Opacity = 0.5;
        FindTarget(point);
        ShowTarget();
    }

    private void FindTarget(Point point)
    {
        _target = null;
        _spot = DropSpot.None;
        foreach (TreeRow row in _rows)
        {
            Rect area = AreaOf(row);
            if (point.Y < area.Top || point.Y >= area.Bottom + 2 || row == _dragging)
            {
                continue;
            }

            _spot = SpotFor(_dragging!, row, (point.Y - area.Top) / area.Height);
            _target = _spot == DropSpot.None ? null : row;
            return;
        }
    }

    private Rect AreaOf(TreeRow row)
    {
        return row.Box.TransformToAncestor(this).TransformBounds(new Rect(0, 0, row.Box.ActualWidth, row.Box.ActualHeight));
    }

    public DropSpot SpotFor(TreeRow moving, TreeRow target, double height)
    {
        DropSpot side = height < 0.5 ? DropSpot.Before : DropSpot.After;
        if (moving.Offer != null)
        {
            if (target.Offer != null)
            {
                return target.Tab == moving.Tab ? side : DropSpot.None;
            }

            bool takesCards = target.Tab.IsPlacement || target.Tab.PageId != null;
            return takesCards && target.Tab != moving.Tab ? DropSpot.Into : DropSpot.None;
        }

        if (target.Offer != null || target.Tab.IsPlacement || target.Tab == moving.Tab)
        {
            return DropSpot.None;
        }

        bool targetOwn = IsOwnPlace(target.Tab);
        bool movingOwn = IsOwnPlace(moving.Tab);
        if (!targetOwn || !movingOwn)
        {
            return target.Tab.ParentId == moving.Tab.ParentId ? side : DropSpot.None;
        }

        bool hasChildren = false;
        foreach (TabModel tab in _project.Tabs)
        {
            if (tab.ParentId == moving.Tab.Id)
            {
                hasChildren = true;
            }
        }
        if (hasChildren)
        {
            return target.Tab.ParentId == null ? side : DropSpot.None;
        }
        if (target.Tab.ParentId == null && height > 0.3 && height < 0.7)
        {
            return DropSpot.Into;
        }

        return side;
    }

    private void ShowTarget()
    {
        _line.Visibility = Visibility.Collapsed;
        _line.BorderThickness = new Thickness(0);
        if (_target == null)
        {
            return;
        }

        Rect area = AreaOf(_target);
        Canvas.SetLeft(_line, area.Left);
        _line.Width = area.Width;
        _line.Visibility = Visibility.Visible;
        if (_spot == DropSpot.Into)
        {
            _line.Background = Brushes.Transparent;
            _line.BorderBrush = Ui.Brush("GoldBrush");
            _line.BorderThickness = new Thickness(2);
            _line.Height = area.Height;
            Canvas.SetTop(_line, area.Top);
            return;
        }

        _line.Background = Ui.Brush("GoldBrush");
        _line.Height = 3;
        Canvas.SetTop(_line, (_spot == DropSpot.Before ? area.Top : area.Bottom) - 2);
    }

    private void StopDrag()
    {
        if (_dragging != null)
        {
            _dragging.Box.Opacity = 1;
        }
        _dragging = null;
        _moving = false;
        _line.Visibility = Visibility.Collapsed;
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        TreeRow? dragged = _dragging;
        TreeRow? target = _target;
        DropSpot spot = _spot;
        bool moved = _moving;
        _target = null;
        _spot = DropSpot.None;
        StopDrag();
        ((UIElement)sender).ReleaseMouseCapture();
        if (dragged == null)
        {
            return;
        }

        if (!moved)
        {
            Picked?.Invoke(dragged.Tab, dragged.Offer);
        }
        else if (target != null)
        {
            DropRow(dragged, target, spot);
        }
    }

    public void DropRow(TreeRow dragged, TreeRow target, DropSpot spot)
    {
        if (dragged.Offer != null)
        {
            CardDropped?.Invoke(dragged.Tab, dragged.Offer, target.Tab, target.Offer, spot);
        }
        else
        {
            TabDropped?.Invoke(dragged.Tab, target.Tab, spot);
        }
    }
}
