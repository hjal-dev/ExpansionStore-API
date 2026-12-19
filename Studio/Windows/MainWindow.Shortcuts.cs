using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private static readonly (string Name, KeyGesture Default)[] Commands =
    {
        ("Design", new KeyGesture(Key.D1, ModifierKeys.Control)),
        ("Items", new KeyGesture(Key.D2, ModifierKeys.Control)),
        ("Add-ons", new KeyGesture(Key.D3, ModifierKeys.Control)),
        ("Settings", new KeyGesture(Key.D4, ModifierKeys.Control)),
        ("Undo", new KeyGesture(Key.Z, ModifierKeys.Control)),
        ("Redo", new KeyGesture(Key.Y, ModifierKeys.Control)),
        ("Find in project", new KeyGesture(Key.F, ModifierKeys.Control)),
        ("Duplicate card", new KeyGesture(Key.D, ModifierKeys.Control)),
        ("Save", new KeyGesture(Key.S, ModifierKeys.Control)),
    };

    private static readonly KeyGestureConverter Gestures = new KeyGestureConverter();

    private Dictionary<string, string> PreviewShortcuts()
    {
        Dictionary<string, string> keys = new Dictionary<string, string>();
        foreach ((string name, KeyGesture _) in Commands)
        {
            KeyGesture gesture = Shortcut(name);
            string key = gesture.Key.ToString();
            string code = key.Length == 1 ? "Key" + key : "Digit" + key[1];
            keys[code + ":" + (int)gesture.Modifiers] = name;
        }
        return keys;
    }

    private KeyGesture Shortcut(string name)
    {
        if (_settings.Shortcuts != null && _settings.Shortcuts.TryGetValue(name, out string? text))
        {
            try
            {
                if (
                    Gestures.ConvertFromInvariantString(text) is KeyGesture gesture
                    && gesture.Key is (>= Key.A and <= Key.Z) or (>= Key.D0 and <= Key.D9)
                )
                {
                    return gesture;
                }
            }
            catch (Exception error) when (error is NotSupportedException or FormatException or ArgumentException) { }
        }
        foreach ((string action, KeyGesture fallback) in Commands)
        {
            if (action == name)
            {
                return fallback;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(name));
    }

    private bool RunShortcut(Key key, ModifierKeys modifiers, RoutedEventArgs args, bool fromDesign = true)
    {
        foreach ((string name, KeyGesture _) in Commands)
        {
            KeyGesture gesture = Shortcut(name);
            if (gesture.Key != key || gesture.Modifiers != modifiers)
            {
                continue;
            }

            switch (name)
            {
                case "Design":
                    OnDesign(this, args);
                    break;
                case "Items":
                    OnBrowseItems(this, args);
                    break;
                case "Add-ons":
                    OnAddons(this, args);
                    break;
                case "Settings":
                    OnSettings(this, args);
                    break;
                case "Undo" when fromDesign && Root.IsVisible:
                    Undo();
                    break;
                case "Redo" when fromDesign && Root.IsVisible:
                    Redo();
                    break;
                case "Save" when fromDesign && Root.IsVisible:
                    SaveWork();
                    break;
                case "Find in project" when fromDesign && Root.IsVisible:
                    ShowSide(true, true);
                    SearchBox.Focus();
                    break;
                case "Duplicate card" when fromDesign && Root.IsVisible && _tab != null && _offer != null && !_offer.Linked:
                    CopyCard(_tab, _offer);
                    break;
                default:
                    return false;
            }
            return true;
        }
        return false;
    }

    private static string GestureText(KeyGesture gesture)
    {
        return Gestures.ConvertToInvariantString(gesture) ?? "";
    }

    private void CaptureShortcut(string name, TextBox box, TextBlock message, KeyEventArgs args)
    {
        args.Handled = true;
        Key key = args.Key == Key.System ? args.SystemKey : args.Key;
        ModifierKeys modifiers = Keyboard.Modifiers;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.Tab)
        {
            args.Handled = key != Key.Tab;
            return;
        }
        if (
            key == Key.F11
            || (modifiers & ModifierKeys.Control) == 0
            || (key is not (>= Key.A and <= Key.Z) and not (>= Key.D0 and <= Key.D9))
            || ((modifiers & ModifierKeys.Shift) == 0 && key is Key.C or Key.V or Key.X or Key.A)
        )
        {
            message.Text = "Use Ctrl with a letter or number. Editing shortcuts and F11 are reserved.";
            return;
        }
        foreach ((string action, KeyGesture _) in Commands)
        {
            KeyGesture existing = Shortcut(action);
            if (action != name && existing.Key == key && existing.Modifiers == modifiers)
            {
                message.Text = "Already used by " + action + ".";
                return;
            }
        }
        _settings.Shortcuts ??= new Dictionary<string, string>();
        box.Text = GestureText(new KeyGesture(key, modifiers));
        _settings.Shortcuts[name] = box.Text;
        _settings.Save();
        message.Text = "";
        SwitchWorkspace(SettingsNav);
        ShowPage();
    }
}
