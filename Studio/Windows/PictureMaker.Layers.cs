using System.IO;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PictureMaker
{
    private void AddFromPc()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            AddPicture(file, Path.GetFileNameWithoutExtension(file));
        }
    }

    private void AddArt()
    {
        ArtPicker picker = new ArtPicker(_exports, _wanted);
        picker.Owner = this;
        if (picker.ShowDialog() == true && picker.Picked != null)
        {
            AddPicture(
                picker.Picked.File,
                picker.Picked.ItemName.Length > 0 ? picker.Picked.ItemName : Path.GetFileNameWithoutExtension(picker.Picked.File)
            );
        }
    }

    public void AddPicture(string file, string name)
    {
        PictureLayer? layer = ReadPicture(file, name);
        if (layer != null)
        {
            AddLayer(layer);
        }
    }

    private static PictureLayer? ReadPicture(string file, string name)
    {
        try
        {
            return PictureLayer.FromFile(file, name);
        }
        catch (Exception)
        {
            Ui.Warn("That picture can't be opened.");
            return null;
        }
    }

    public void AddText()
    {
        TextStyle text = new TextStyle();
        text.Text = "YOUR TEXT";
        AddLayer(PictureLayer.FromText(text));
        if (_textBox != null)
        {
            _textBox.Focus();
            _textBox.SelectAll();
        }
    }

    private void AddLayer(PictureLayer layer)
    {
        Remember("");
        _design.Layers.Add(layer);
        Refresh(_design.Layers.Count - 1);
    }

    private void CopyLayer()
    {
        PictureLayer? layer = Selected;
        if (layer == null)
        {
            return;
        }

        int index = SelectedLayer;
        Remember("");
        PictureLayer copy = layer.Copy();
        copy.Adjust = MakeAdjust(layer.Adjust.Zoom, layer.Adjust.X + 0.04, layer.Adjust.Y + 0.04);
        _design.Layers.Insert(index + 1, copy);
        Refresh(index + 1);
    }

    private void MoveLayer(int step)
    {
        int index = SelectedLayer;
        int target = index + step;
        if (index < 0 || target < 0 || target >= _design.Layers.Count)
        {
            return;
        }

        Remember("");
        PictureLayer layer = _design.Layers[index];
        _design.Layers.RemoveAt(index);
        _design.Layers.Insert(target, layer);
        Refresh(target);
    }

    private void RemoveLayer()
    {
        int index = SelectedLayer;
        if (index >= 0)
        {
            Remember("");
            _design.Layers.RemoveAt(index);
            Refresh(Math.Min(index, _design.Layers.Count - 1));
        }
    }

    private void CentreLayer()
    {
        PictureLayer? layer = Selected;
        if (layer != null)
        {
            Remember("");
            layer.Adjust = MakeAdjust(layer.Adjust.Zoom, 0, 0);
            _view.InvalidateVisual();
        }
    }

    private void FlipLayer()
    {
        PictureLayer? layer = Selected;
        if (layer != null)
        {
            Remember("");
            layer.Flip = !layer.Flip;
            _view.InvalidateVisual();
        }
    }

    private void ResetLayer()
    {
        PictureLayer? layer = Selected;
        if (layer != null)
        {
            Remember("");
            layer.Adjust = new PictureAdjust();
            layer.Rotation = 0;
            layer.Opacity = 1;
            layer.Flip = false;
            ShowSelected();
        }
    }
}
