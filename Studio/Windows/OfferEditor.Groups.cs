using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class OfferEditor
{
    private void ShowParts()
    {
        Ui.Heading(_rewards, "Inside this group (" + _offer.Parts.Count + ")");
        Ui.Label(_rewards, "Also sold separately.");
        foreach (PartLine part in _offer.Parts.ToArray())
        {
            OfferModel? card = CardOf(part);
            if (card != null)
            {
                Ui.Row(
                    _rewards,
                    card.Name + "  (own card, " + card.Price.ToString("N0", CultureInfo.InvariantCulture) + " TC)",
                    null,
                    delegate
                    {
                        RemoveCardPart(part, card);
                    }
                );
                continue;
            }

            StackPanel fields = Ui.Box(_rewards);
            Ui.TextField(
                fields,
                "Name in the list",
                part.Name,
                delegate(string text)
                {
                    part.Name = text;
                    _offer.PartsEdited = true;
                    CardChanged?.Invoke();
                }
            );
            Ui.TextField(
                fields,
                "Small text",
                part.Description,
                delegate(string text)
                {
                    part.Description = text;
                    _offer.PartsEdited = true;
                    CardChanged?.Invoke();
                }
            );
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            Image image = new Image
            {
                Width = 44,
                Height = 44,
                Margin = new Thickness(0, 0, 10, 0),
                Source = ImageTool.TryRead(part.Picture?.File, 100),
            };
            row.Children.Add(image);
            Ui.Button(
                row,
                "Picture",
                delegate
                {
                    string? file = MainWindow.AskForPicture();
                    if (file != null)
                    {
                        part.Picture = ImageTool.MakeCard(file, 700, 700, true);
                        _offer.PartsEdited = true;
                        RewardsChanged();
                    }
                }
            );
            fields.Children.Add(row);
        }

        WrapPanel buttons = Ui.Buttons(_rewards);
        Ui.GoldButton(buttons, "+ Put cards in this group", AddCards, "The user gets everything these cards give");
        if (OfferTools.MissingFromGroup(_offer, _project, _snapshot).Count > 0)
        {
            Ui.Button(
                buttons,
                "Update from its cards",
                delegate
                {
                    foreach (PartLine part in _offer.Parts)
                    {
                        OfferModel? card = CardOf(part);
                        if (card != null)
                        {
                            OfferTools.AddMissing(_offer, card);
                        }
                    }
                    RewardsChanged();
                },
                "Adds what its cards give now"
            );
        }
    }

    private void RemoveCardPart(PartLine part, OfferModel card)
    {
        _offer.Parts.Remove(part);
        _offer.CoveredOffers.Remove(part.OfferId);
        OfferTools.RemoveGives(_offer, card);
        RewardsChanged();
    }

    private void AddCards()
    {
        List<PickRow> rows = new List<PickRow>();
        foreach (TabModel tab in _project.Tabs)
        {
            foreach (OfferModel card in tab.Offers)
            {
                if (card != _offer && !card.Linked && !card.IsGroup)
                {
                    rows.Add(
                        new PickRow
                        {
                            Id = card.Id,
                            Name = card.Name,
                            Group = tab.ShownName(_snapshot),
                            Note = card.Price + " TC",
                            Tag = card,
                        }
                    );
                }
            }
        }
        if (rows.Count == 0)
        {
            Ui.Warn("This add-on has no other cards yet.");
            return;
        }

        foreach (PickRow row in Pick("Pick cards for this group", rows))
        {
            OfferTools.AddCardToGroup(_offer, (OfferModel)row.Tag!);
        }
        RewardsChanged();
    }
}
