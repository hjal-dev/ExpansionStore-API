using System.IO;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;
using Microsoft.Win32;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private void ShowVoicePreviews()
    {
        Expander section = new Expander
        {
            Header = "Voice pack",
            IsExpanded = _offer.BearVoicePreviews.Count + _offer.UsecVoicePreviews.Count > 0,
        };
        StackPanel content = new StackPanel();
        section.Content = content;
        _pictures.Children.Add(section);

        WrapPanel art = Ui.Buttons(content);
        Ui.Button(art, "BEAR portrait art", () => MakeVoiceArt("BEAR"), "Name the card first. The name is part of the picture.");
        Ui.Button(art, "USEC portrait art", () => MakeVoiceArt("USEC"), "Name the card first. The name is part of the picture.");
        AddVoiceClips(content, "BEAR", _offer.BearVoicePreviews);
        AddVoiceClips(content, "USEC", _offer.UsecVoicePreviews);
    }

    private void AddVoiceClips(Panel content, string faction, List<ImageRef> clips)
    {
        WrapPanel actions = Ui.Buttons(content);
        Ui.Button(actions, "Add " + faction + " clips", () => PickVoiceClips(clips), "16-bit PCM WAV. Each click plays the next clip.");
        for (int i = 0; i < clips.Count; i++)
        {
            ImageRef clip = clips[i];
            Ui.Button(actions, "Remove clip " + (i + 1), () =>
            {
                clips.Remove(clip);
                VoicePreviewsChanged();
            });
        }
    }

    private void PickVoiceClips(List<ImageRef> clips)
    {
        OpenFileDialog dialog = new OpenFileDialog { Filter = "WAV audio (*.wav)|*.wav", Multiselect = true };
        if (dialog.ShowDialog(_owner) != true)
        {
            return;
        }

        Directory.CreateDirectory(ImageTool.WorkFolder);
        foreach (string file in dialog.FileNames)
        {
            using FileStream stream = File.OpenRead(file);
            using BinaryReader reader = new BinaryReader(stream);
            if (!IsVoiceWave(reader))
            {
                MessageBox.Show(_owner, Path.GetFileName(file) + " must be a mono or stereo 16-bit PCM WAV under 16 MB.", "Voice preview");
                continue;
            }

            string id = Ids.NewId();
            string target = Path.Combine(ImageTool.WorkFolder, id + ".wav");
            stream.Position = 0;
            using (FileStream output = File.Create(target))
            {
                stream.CopyTo(output);
            }
            clips.Add(
                new ImageRef
                {
                    Url = "/files/shop/" + id + ".wav",
                    File = target,
                    Pending = true,
                }
            );
        }
        VoicePreviewsChanged();
    }

    private static bool IsVoiceWave(BinaryReader reader)
    {
        Stream stream = reader.BaseStream;
        if (stream.Length < 44 || stream.Length > 16 * 1024 * 1024)
        {
            return false;
        }
        if (reader.ReadUInt32() != 0x46464952)
        {
            return false;
        }

        stream.Position = 8;
        if (reader.ReadUInt32() != 0x45564157)
        {
            return false;
        }

        int channels = 0;
        while (stream.Position <= stream.Length - 8)
        {
            uint chunk = reader.ReadUInt32();
            int length = reader.ReadInt32();
            if (length < 0 || length > stream.Length - stream.Position)
            {
                return false;
            }
            if (chunk == 0x20746D66 && length >= 16)
            {
                int format = reader.ReadUInt16();
                channels = reader.ReadUInt16();
                int rate = reader.ReadInt32();
                stream.Position += 6;
                if (format != 1 || channels < 1 || channels > 2 || rate < 8000 || rate > 96000 || reader.ReadUInt16() != 16)
                {
                    return false;
                }
                length -= 16;
            }
            else if (chunk == 0x61746164)
            {
                int samples = length / 2;
                return channels > 0 && samples > 0 && samples % channels == 0;
            }
            stream.Position += length + (length & 1);
        }
        return false;
    }

    private void VoicePreviewsChanged()
    {
        _offer.PicturesEdited = true;
        ShowPictures();
        CardChanged?.Invoke();
    }

    private void MakeVoiceArt(string faction)
    {
        OpenFileDialog dialog = new OpenFileDialog { Filter = "Portrait (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(_owner) != true)
        {
            return;
        }

        string name = string.IsNullOrWhiteSpace(_offer.Name) ? faction : _offer.Name;
        VoiceArt? art = VoiceArt.Create(_install, faction == "BEAR", dialog.FileName, name);
        if (art == null)
        {
            Ui.Warn("Studio couldn't open that portrait or the voice card picture. Try another portrait or reinstall Expansion Store.");
            return;
        }

        CardShape shape = _offer.Shape;
        _offer.Card = ImageTool.MakeCard(art.Save(shape.PixelWidth, shape.PixelHeight), shape.PixelWidth, shape.PixelHeight, false);
        _offer.Wide = ImageTool.MakeCard(
            art.Save(CardShape.WideWidth, CardShape.WideHeight),
            CardShape.WideWidth,
            CardShape.WideHeight,
            false
        );
        PicturesChanged();
    }
}
