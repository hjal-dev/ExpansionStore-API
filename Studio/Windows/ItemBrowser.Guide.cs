namespace ExpansionStore.App.Windows;

public partial class ItemBrowser
{
    private readonly GuideBar _guide = new GuideBar();

    public GuideBar Guide
    {
        get { return _guide; }
    }

    private void BuildGuide()
    {
        _guide.Add(
            new GuideStep
            {
                Title = "Find your item",
                Text = delegate
                {
                    return "Type a name, like M4A1 or Slick, or use the categories on the left. Modded items are listed too.";
                },
                Where = _search,
                Done = delegate
                {
                    return _search.Text.Length > 0;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Select it",
                Text = delegate
                {
                    return "Click it in the list. Hold Ctrl to select several. Builds and kits you saved in game are listed too.";
                },
                Where = _list,
                Done = delegate
                {
                    return _list.SelectedItems.Count > 0;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Start the game",
                Text = delegate
                {
                    return _studio.GameReady
                        ? "The game is ready. Press Next."
                        : "Start the server and the game, and stay in the main menu. This corner shows when the game is ready.";
                },
                Where = _studio,
                Done = delegate
                {
                    return _studio.GameReady;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Make the picture",
                Text = delegate
                {
                    return "Pick a size, then press 'Make picture'. With 'Pose' you can turn and zoom the item first. The background is transparent.";
                },
                Where = _studio,
                Done = delegate
                {
                    return _madePicture;
                },
            }
        );
        _guide.Add(
            new GuideStep
            {
                Title = "Put it on a card",
                Text = delegate
                {
                    return "Select your card in the main window. Under 'Look', press 'Picture maker', then 'Add card art'.";
                },
            }
        );
        _studio.Changed += _guide.Refresh;
    }

    private void ToggleGuide()
    {
        if (_guide.IsOpen)
        {
            _guide.Close();
        }
        else
        {
            _guide.Open(0);
        }
    }
}
