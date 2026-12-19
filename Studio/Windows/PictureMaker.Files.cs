using System.IO;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class PictureMaker
{
    private void StartOver()
    {
        Remember("");
        _design = new PictureDesign();
        Refresh(-1);
    }

    public void Use()
    {
        if (_design.IsEmpty)
        {
            Ui.Warn("Add a picture or text first.");
            return;
        }

        ResultFile = ImageTool.MakeDesign(_design, _width, _height, false, true);
        _used = true;
        if (Owner != null)
        {
            DialogResult = true;
        }
    }

    private void OpenFromFile()
    {
        string? file = MainWindow.AskForPicture();
        if (file == null)
        {
            return;
        }

        PictureDesign? design = DesignFile.Read(file);
        if (design == null)
        {
            Ui.Warn("That picture has no layers. Use 'Add picture' instead.");
            return;
        }

        Remember("");
        _design = design;
        Refresh(_design.Layers.Count - 1);
    }

    private void SaveAsFile()
    {
        if (_design.IsEmpty)
        {
            Ui.Warn("Add a picture or text first.");
            return;
        }

        SaveFileDialog dialog = new SaveFileDialog();
        dialog.Title = "Save the picture";
        dialog.Filter = "Picture you can edit later (keeps the layers)|*.png|Plain picture to share|*.png";
        dialog.FileName = "picture.png";
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            File.Copy(ImageTool.MakeDesign(_design, _width, _height, true, dialog.FilterIndex == 1), dialog.FileName, true);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Ui.Warn("Couldn't save the picture: " + error.Message);
        }
    }
}
