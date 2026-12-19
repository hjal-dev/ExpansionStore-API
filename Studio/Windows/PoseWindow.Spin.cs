using System.IO;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class PoseWindow
{
    public void MakeSpin()
    {
        if (!_ready || _spinning)
        {
            return;
        }

        _spinning = true;
        _lighting.IsEnabled = false;
        _skip = _waiting;
        _turns.Clear();
        _save.IsEnabled = false;
        _spin.IsEnabled = false;
        if (!_skip)
        {
            AskTurn();
        }
    }

    private void AskTurn()
    {
        PoseView view = _view.Copy();
        view.Yaw += _turns.Count * 360.0 / SpinFrames;
        _waiting = true;
        _note.Text = "Spinning... " + (_turns.Count + 1) + " of " + SpinFrames;
        _link.Show(view, _width, _height, true);
    }

    private void TakeTurn(PoseFrame frame)
    {
        if (_skip)
        {
            _skip = false;
            AskTurn();
            return;
        }

        _turns.Add(frame);
        if (_turns.Count < SpinFrames)
        {
            AskTurn();
            return;
        }

        SaveSpin();
    }

    private async void SaveSpin()
    {
        _note.Text = "Saving the spin...";
        byte[]? behind = DrawBackground(_turns[0].Width, _turns[0].Height);
        List<PoseFrame> turns = new List<PoseFrame>(_turns);
        string file = Path.Combine(_spins, _entry.Id + "-" + Ids.NewId().Substring(16) + ".png");
        try
        {
            await Task.Run(
                delegate
                {
                    Directory.CreateDirectory(_spins);
                    if (behind != null)
                    {
                        foreach (PoseFrame turn in turns)
                        {
                            PutBehind(turn.Pixels, behind);
                        }
                    }
                    MovingFile.WritePng(file, turns, SpinFrameTime);
                }
            );
            SpinFile = file;
            _note.Text = "Spin saved. Use Add moving picture to place it on a card.";
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            _note.Text = "Couldn't save the spin: " + error.Message;
        }

        _turns.Clear();
        _spinning = false;
        _lighting.IsEnabled = true;
        if (!_closed && _ready)
        {
            _save.IsEnabled = true;
            _spin.IsEnabled = true;
            _changed = true;
            Push();
        }
    }
}
