using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private static bool _extrasOpen;
    private string? _automaticSource;

    private void RefitCard()
    {
        string? source = _offer.Card?.Source ?? _offer.Card?.File;
        if (source != null && System.IO.File.Exists(source))
        {
            bool whole = _offer.Card?.Whole == true;
            _offer.Card = ImageTool.MakeCard(source, _offer.Shape.PixelWidth, _offer.Shape.PixelHeight, !whole);
            _offer.Card.Whole = whole;
        }
    }

    private void PicturesChanged()
    {
        string? source = AutomaticSource();
        if (_offer.Purchase != null && _offer.Purchase.Source == _automaticSource && source != _automaticSource)
        {
            _offer.Purchase = null;
        }
        if (_offer.MorePictures.Count > 0)
        {
            _offer.PicturesEdited = true;
        }
        ShowPictures();
        CardChanged?.Invoke();
    }

    private void ShowPictures()
    {
        _automaticSource = AutomaticSource();
        _pictures.Children.Clear();
        WrapPanel row = new WrapPanel();
        row.Children.Add(PicturePreview(_offer.Card, "Card", 110, PickCard));
        if (!_offer.Linked)
        {
            row.Children.Add(PicturePreview(_offer.Wide, "Product page", 190, PickWide));
            row.Children.Add(
                PicturePreview(
                    _offer.Purchase ?? _offer.Wide ?? _offer.Card,
                    _offer.Purchase == null ? "Purchase confirmation (automatic)" : "Purchase confirmation",
                    190,
                    AdjustPurchase
                )
            );
        }
        _pictures.Children.Add(row);

        WrapPanel cardButtons = Ui.Buttons(_pictures);
        Ui.GoldButton(
            cardButtons,
            _offer.Card == null ? "Choose picture" : "Change picture",
            PickCard,
            "For the card and the product page"
        );
        if (_install.ReadExports().Count > 0)
        {
            Ui.Button(cardButtons, "Use in-game card art", PickArt, "Pictures you made in game with the card art export");
        }
        bool hasLayers = DesignFile.HasDesign(_offer.Card?.Source);
        Ui.Button(
            cardButtons,
            hasLayers ? "Edit in picture maker" : "Picture maker",
            MakePicture,
            hasLayers ? "Opens this picture with its layers" : "Combine pictures and text"
        );
        if (_offer.Card?.Source != null)
        {
            Ui.Toggle(_pictures, "Show the whole picture", _offer.Card.Whole, RemakeCard, "Off: the edges are cut off to fill the card");
        }

        bool canAdjustCard = _offer.Card?.Source != null;
        bool hasOwnWide = !_offer.Linked && _offer.Wide != null && _offer.Wide != _offer.Card;
        bool canAdjustWide = hasOwnWide && (canAdjustCard || _offer.Wide!.Source != null);
        bool canAdjustPurchase = !_offer.Linked && PurchaseSource() != null;
        if (canAdjustCard || canAdjustWide || canAdjustPurchase)
        {
            WrapPanel adjustButtons = Ui.Buttons(_pictures);
            if (canAdjustCard)
            {
                Ui.Button(adjustButtons, "Adjust card picture", AdjustCard, "Move and zoom the picture on the card");
            }
            if (canAdjustWide)
            {
                Ui.Button(adjustButtons, "Adjust product picture", AdjustWide, "Move and zoom the big picture on the product page");
            }
            if (canAdjustPurchase)
            {
                Ui.Button(
                    adjustButtons,
                    "Adjust purchase picture",
                    AdjustPurchase,
                    "Move and zoom the picture in the purchase confirmation"
                );
            }
            if (_offer.Purchase != null)
            {
                Ui.Button(
                    adjustButtons,
                    "Back to automatic",
                    delegate
                    {
                        _offer.Purchase = null;
                        PicturesChanged();
                    },
                    "The purchase confirmation uses the product page picture again"
                );
            }
        }

        if (!_offer.Linked)
        {
            ShowVoicePreviews();
        }
        AddMoving();
        Ui.Label(_pictures, "Best size for this card: " + _offer.Shape.PixelWidth + " x " + _offer.Shape.PixelHeight + " pixels.");
        if (!_offer.Linked)
        {
            AddPictureExtras();
        }
    }

    private void AddMoving()
    {
        WrapPanel buttons = Ui.Buttons(_pictures);
        Ui.Button(
            buttons,
            _offer.Moving == null ? "Add moving picture" : "Change moving picture",
            PickMoving,
            "A GIF, MP4, WebM, WebP or a spin you made in Pose"
        );
        if (_offer.Moving == null)
        {
            return;
        }

        Ui.Button(
            buttons,
            "Remove moving picture",
            delegate
            {
                _offer.Moving = null;
                PicturesChanged();
            }
        );
        Ui.Choice(
            _pictures,
            "Moving picture plays",
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("hover", "When the mouse is on the card"),
                new KeyValuePair<string, string>("loop", "All the time"),
            },
            _offer.MovingRepeats ? "loop" : "hover",
            delegate(string picked)
            {
                _offer.MovingRepeats = picked == "loop";
                CardChanged?.Invoke();
            }
        );
    }

    private void PickMoving()
    {
        Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();
        dialog.Title = "Choose a moving picture";
        dialog.Filter = "Moving pictures|*.gif;*.mp4;*.webm;*.webp;*.png;*.apng;*.m4v;*.mov|All files|*.*";
        if (System.IO.Directory.Exists(_install.SpinsFolder))
        {
            dialog.InitialDirectory = _install.SpinsFolder;
        }
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        MovingWindow window = new MovingWindow(
            dialog.FileName,
            _offer.Shape.PixelWidth,
            _offer.Shape.PixelHeight,
            _offer.Card?.Source == null
        );
        window.Owner = _owner;
        if (window.ShowDialog() == true && window.Result != null)
        {
            UseMoving(window.Result, window.Still);
        }
    }

    public void UseMoving(ImageRef moving, string? still)
    {
        _offer.Moving = moving;
        if (still != null)
        {
            UseCard(still, false, new PictureAdjust());
            return;
        }
        PicturesChanged();
    }

    private void AddPictureExtras()
    {
        StackPanel extras = new StackPanel();
        WrapPanel buttons = Ui.Buttons(extras);
        Ui.Button(buttons, "Different product page picture", PickWide, "Use another picture on the product page");
        Ui.Button(buttons, "Different purchase picture", PickPurchase, "Use another picture in the purchase confirmation");
        Ui.Button(buttons, "Add another picture", PickMore, "Extra pictures on the product page");
        foreach (ImageRef more in _offer.MorePictures.ToArray())
        {
            Ui.Row(
                extras,
                "Extra picture " + (_offer.MorePictures.IndexOf(more) + 1),
                null,
                delegate
                {
                    _offer.MorePictures.Remove(more);
                    _offer.PicturesEdited = true;
                    PicturesChanged();
                }
            );
        }

        Expander expander = new Expander();
        expander.Header = "More pictures" + (_offer.MorePictures.Count > 0 ? " (" + _offer.MorePictures.Count + ")" : "");
        expander.Margin = new Thickness(0, 10, 0, 0);
        expander.HorizontalAlignment = HorizontalAlignment.Stretch;
        expander.IsExpanded = _extrasOpen || _offer.MorePictures.Count > 0;
        expander.Expanded += delegate
        {
            _extrasOpen = true;
        };
        expander.Collapsed += delegate
        {
            _extrasOpen = false;
        };
        expander.Content = extras;
        _pictures.Children.Add(expander);
    }

    private void RemakeCard(bool whole)
    {
        string? source = _offer.Card?.Source;
        if (IsMissing(source))
        {
            ShowPictures();
            return;
        }

        UseCard(source, whole, _offer.Card!.Adjust);
    }

    private void UseCard(string file, bool whole, PictureAdjust adjust)
    {
        bool wideFollows =
            _offer.Wide == null || _offer.Wide == _offer.Card || _offer.Wide.Source == null || _offer.Wide.Source == _offer.Card?.Source;
        bool keepWide =
            wideFollows && _offer.Card?.Source == file && _offer.Wide != null && _offer.Wide != _offer.Card && !_offer.Wide.Adjust.IsPlain;
        _offer.Card = ImageTool.MakeCard(file, _offer.Shape.PixelWidth, _offer.Shape.PixelHeight, !whole, adjust);
        _offer.Card.Whole = whole;
        if (!_offer.Linked && wideFollows && !keepWide)
        {
            _offer.Wide = WideFrom(_offer);
        }
        PicturesChanged();
    }

    private void MakePicture()
    {
        StoreFont.Load(_install.WebFolder);
        PictureMaker maker = new PictureMaker(
            _offer.Shape.PixelWidth,
            _offer.Shape.PixelHeight,
            _install.ReadExports(),
            ItemsOnCard(),
            DesignFile.Read(_offer.Card?.Source)
        );
        maker.Owner = _owner;
        if (maker.ShowDialog() == true && maker.ResultFile != null)
        {
            UseCard(maker.ResultFile, false, new PictureAdjust());
        }
    }

    private void AdjustCard()
    {
        string? source = _offer.Card?.Source;
        if (IsMissing(source))
        {
            return;
        }

        bool whole = _offer.Card!.Whole;
        PictureAdjuster adjuster = new PictureAdjuster(
            "Adjust card picture",
            source,
            _offer.Shape.PixelWidth,
            _offer.Shape.PixelHeight,
            !whole,
            _offer.Card.Adjust,
            false
        );
        adjuster.Owner = _owner;
        if (adjuster.ShowDialog() == true)
        {
            UseCard(source, whole, adjuster.Adjust);
        }
    }

    private void AdjustWide()
    {
        string? source = _offer.Wide?.Source ?? _offer.Card?.Source;
        if (IsMissing(source))
        {
            return;
        }

        PictureAdjust start = _offer.Wide!.Adjust;
        if (start.IsPlain)
        {
            start = StartForWide(source);
        }

        PictureAdjuster adjuster = new PictureAdjuster(
            "Adjust product picture",
            source,
            CardShape.WideWidth,
            CardShape.WideHeight,
            true,
            start,
            true
        );
        adjuster.Owner = _owner;
        if (adjuster.ShowDialog() == true)
        {
            _offer.Wide = ImageTool.MakeCard(source, CardShape.WideWidth, CardShape.WideHeight, true, adjuster.Adjust);
            PicturesChanged();
        }
    }

    private string? AutomaticSource()
    {
        return _offer.Wide?.Source ?? _offer.Card?.Source;
    }

    private string? PurchaseSource()
    {
        return _offer.Purchase?.Source ?? AutomaticSource();
    }

    private PictureAdjust StartForPurchase(string source)
    {
        if (_offer.Purchase != null)
        {
            return _offer.Purchase.Adjust;
        }

        if (_offer.Wide != null && _offer.Wide != _offer.Card)
        {
            bool madeFromCard = _offer.Wide.Source == _offer.Card?.Source;
            return _offer.Wide.Adjust.IsPlain && madeFromCard ? StartForWide(source) : _offer.Wide.Adjust;
        }

        PictureAdjust card = _offer.Card!.Adjust;
        if (!_offer.Card.Whole)
        {
            return card;
        }

        System.Windows.Media.Imaging.BitmapSource picture = ImageTool.Read(source);
        double scaleX = (double)CardShape.WideWidth / picture.PixelWidth;
        double scaleY = (double)CardShape.WideHeight / picture.PixelHeight;
        return new PictureAdjust
        {
            Zoom = card.Zoom * Math.Min(scaleX, scaleY) / Math.Max(scaleX, scaleY),
            X = card.X,
            Y = card.Y,
        };
    }

    private void AdjustPurchase()
    {
        string? source = PurchaseSource();
        if (IsMissing(source))
        {
            return;
        }

        StoreFont.Load(_install.WebFolder);
        PictureAdjuster adjuster = new PictureAdjuster(
            "Adjust purchase picture",
            source,
            CardShape.WideWidth,
            CardShape.WideHeight,
            true,
            StartForPurchase(source),
            false
        );
        adjuster.ShowAsPurchase(_offer.Name, _offer.Subtitle);
        adjuster.Owner = _owner;
        if (adjuster.ShowDialog() == true)
        {
            _offer.Purchase = ImageTool.MakeCard(source, CardShape.WideWidth, CardShape.WideHeight, true, adjuster.Adjust);
            PicturesChanged();
        }
    }

    private static bool IsMissing([System.Diagnostics.CodeAnalysis.NotNullWhen(false)] string? source)
    {
        if (System.IO.File.Exists(source))
        {
            return false;
        }

        Ui.Warn("The original picture is gone. Choose it again.");
        return true;
    }

    private static bool IsWide(System.Windows.Media.Imaging.BitmapSource picture)
    {
        return picture.PixelWidth >= picture.PixelHeight * 1.6 && picture.PixelWidth <= picture.PixelHeight * 2.4;
    }

    private HashSet<string> ItemsOnCard()
    {
        HashSet<string> items = new HashSet<string>();
        foreach (ItemLine line in _offer.Items)
        {
            items.Add(line.Tpl);
        }
        foreach (TreeLine tree in _offer.Trees)
        {
            items.Add(tree.RootTpl);
        }

        return items;
    }

    private static PictureAdjust StartForWide(string source)
    {
        System.Windows.Media.Imaging.BitmapSource picture = ImageTool.Read(source);
        if (IsWide(picture))
        {
            return new PictureAdjust();
        }

        double scaleX = (double)CardShape.WideWidth / picture.PixelWidth;
        double scaleY = (double)CardShape.WideHeight / picture.PixelHeight;
        return new PictureAdjust { Zoom = Math.Min(scaleX, scaleY) / Math.Max(scaleX, scaleY) };
    }

    private void PickMore()
    {
        string? file = MainWindow.AskForPicture();
        if (file == null)
        {
            return;
        }

        _offer.MorePictures.Add(ImageTool.MakeCard(file, CardShape.WideWidth, CardShape.WideHeight, true));
        _offer.PicturesEdited = true;
        PicturesChanged();
    }

    private static StackPanel PicturePreview(ImageRef? picture, string caption, double width, Action pick)
    {
        StackPanel box = new StackPanel();
        box.Margin = new Thickness(0, 0, 10, 8);
        Border frame = new Border();
        frame.Width = width;
        frame.Height = 96;
        frame.Background = Ui.Brush("PageBrush");
        frame.BorderBrush = Ui.Brush("LineBrush");
        frame.BorderThickness = new Thickness(1);
        Image image = new Image();
        image.Source = ImageTool.TryRead(picture?.File, 400);
        image.Stretch = Stretch.Uniform;
        frame.Child = image;
        frame.Cursor = System.Windows.Input.Cursors.Hand;
        frame.ToolTip = "Click to change it";
        frame.MouseEnter += delegate
        {
            frame.BorderBrush = Ui.Brush("GoldBrush");
        };
        frame.MouseLeave += delegate
        {
            frame.BorderBrush = Ui.Brush("LineBrush");
        };
        frame.MouseLeftButtonUp += delegate
        {
            pick();
        };
        box.Children.Add(frame);
        Ui.Label(box, caption);
        return box;
    }

    private void PickCard()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            UseCard(file, _offer.Card?.Whole == true, new PictureAdjust());
        }
    }

    public static ImageRef? WideFrom(OfferModel offer)
    {
        if (offer.Card == null)
        {
            return null;
        }

        if (offer.Ratio == "1:2" && offer.Shape.PixelWidth == CardShape.WideWidth)
        {
            return offer.Card;
        }

        string? source = offer.Card.Source ?? offer.Card.File;
        if (source == null || !System.IO.File.Exists(source))
        {
            return offer.Card;
        }

        System.Windows.Media.Imaging.BitmapSource picture = ImageTool.Read(source);
        return ImageTool.MakeCard(source, CardShape.WideWidth, CardShape.WideHeight, IsWide(picture));
    }

    private void PickArt()
    {
        List<ExportedArt> exports = _install.ReadExports();
        if (exports.Count == 0)
        {
            Ui.Warn("No card art yet. Make some in Items, or in game with F12 > Expansion Store Card Art.");
            return;
        }

        ArtPicker picker = new ArtPicker(exports, ItemsOnCard());
        picker.Owner = _owner;
        if (picker.ShowDialog() != true || picker.Picked == null)
        {
            return;
        }

        ExportedArt art = picker.Picked;
        _offer.Card = ImageTool.MakeCard(art.File, _offer.Shape.PixelWidth, _offer.Shape.PixelHeight, art.Shape != ExportedArt.ItemShape);
        if (!_offer.Linked)
        {
            _offer.Wide = WideFrom(_offer);
        }
        foreach (ExportedArt other in exports)
        {
            if (
                !_offer.Linked
                && other.Shape == "Wide"
                && other.ItemId.Length > 0
                && other.ItemId == art.ItemId
                && other.ItemName == art.ItemName
                && _offer.Wide != _offer.Card
            )
            {
                _offer.Wide = ImageTool.MakeCard(other.File, CardShape.WideWidth, CardShape.WideHeight, true);
                break;
            }
        }
        PicturesChanged();
    }

    private void PickWide()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            _offer.Wide = ImageTool.MakeCard(file, CardShape.WideWidth, CardShape.WideHeight, true);
            PicturesChanged();
        }
    }

    private void PickPurchase()
    {
        string? file = MainWindow.AskForPicture();
        if (file != null)
        {
            UsePurchase(file);
        }
    }

    public void UsePurchase(string file)
    {
        _offer.Purchase = ImageTool.MakeCard(file, CardShape.WideWidth, CardShape.WideHeight, true);
        PicturesChanged();
    }
}
