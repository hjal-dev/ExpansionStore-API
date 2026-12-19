using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public class TreeRow
{
    public TabModel Tab { get; set; } = new TabModel();
    public OfferModel? Offer { get; set; }
    public Border Box { get; set; } = new Border();
}
