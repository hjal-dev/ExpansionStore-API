using System.Runtime.InteropServices;
using System.Windows;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private void PasteFromClipboard()
    {
        string text;
        try
        {
            text = Clipboard.GetText();
        }
        catch (COMException)
        {
            Status.Text = "Another program is using the clipboard. Try again.";
            return;
        }

        PasteIds(text);
    }

    public void PasteIds(string text)
    {
        if (_offer == null || _snapshot == null || _install == null)
        {
            return;
        }
        if (_offer.Linked)
        {
            Status.Text = "This card only shows another card. Add things to the original.";
            return;
        }

        List<string> ids = CardFiller.FindIds(text);
        if (ids.Count == 0)
        {
            Status.Text = "No ids copied. Copy IDs from Items first.";
            return;
        }

        List<string> unknown = new List<string>();
        ItemLibrary library = new ItemLibrary(_snapshot, _install.ReadBuilds());
        List<LibraryEntry> entries = CardFiller.FindEntries(library, ids, unknown);
        if (entries.Count > 0)
        {
            CardFiller.Add(_offer, entries, _snapshot);
            if (_offer.IsGroup)
            {
                OfferTools.SyncParts(_offer, _project, _snapshot);
            }
            _page = "Gives";
            Rebuild();
        }

        string added = entries.Count == 1 ? "Added " + entries[0].Name + "." : "Added " + entries.Count + ".";
        Status.Text = (entries.Count > 0 ? added + " " : "") + (unknown.Count > 0 ? "Not found: " + string.Join(", ", unknown) : "");
    }
}
