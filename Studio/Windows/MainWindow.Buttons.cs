using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private void OnKey(object sender, KeyEventArgs e)
    {
        if (
            !_fullscreen
            && e.OriginalSource is not TextBox { Tag: "ShortcutCapture" }
            && RunShortcut(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers, e, sender == DesignWindow)
        )
        {
            e.Handled = true;
            return;
        }
        if (!Root.IsVisible || sender != DesignWindow)
        {
            return;
        }
        if (e.Key == Key.F11 || (_fullscreen && e.Key == Key.Escape))
        {
            e.Handled = true;
            if (!e.IsRepeat)
            {
                SetFullscreen(!_fullscreen);
            }
            return;
        }
        if (_fullscreen)
        {
            e.Handled = e.Key != Key.System;
            return;
        }
        bool control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (control && e.Key == Key.V && _offer != null && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase)
        {
            PasteFromClipboard();
            e.Handled = true;
        }
    }

    private void OnUndo(object sender, RoutedEventArgs e)
    {
        Undo();
    }

    private void OnRedo(object sender, RoutedEventArgs e)
    {
        Redo();
    }

    private void OnDetails(object sender, RoutedEventArgs e)
    {
        ShowSide(false, true);
        _details = true;
        ShowEditor();
    }

    private void OnSearch(object sender, TextChangedEventArgs e)
    {
        SearchNote.Visibility = SearchBox.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowTree();
    }

    private void OnMarks(object sender, RoutedEventArgs e)
    {
        ShowPage();
    }

    private void OnCloser(object sender, RoutedEventArgs e)
    {
        _settings.ZoomedIn = CloserBox.IsChecked == true;
        _preview.Closer = _settings.ZoomedIn;
    }

    private void OnProduct(object sender, RoutedEventArgs e)
    {
        _product = _product.Length > 0 ? "" : _offer?.Id ?? "";
        ShowPage();
    }

    private void OnPickFolder(object sender, RoutedEventArgs e)
    {
        PickFolder();
    }
}
