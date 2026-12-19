using System.Windows;
using System.Windows.Controls;
using ExpansionStore.App.Data;

namespace ExpansionStore.App.Windows;

public partial class MainWindow
{
    private void AddTokenOffer()
    {
        if (!NeedSnapshot() || _snapshot!.FindTab(Snapshot.TokensTabId)?.OpenForCards != true)
        {
            Status.Text = "Connect to an updated Expansion Store to add a token offer.";
            return;
        }

        TokenOfferWindow window = new TokenOfferWindow { Owner = DesignWindow };
        if (window.ShowDialog() != true)
        {
            return;
        }

        TabModel? tab = TabForNewCard();
        if (tab == null)
        {
            return;
        }
        OfferModel offer = new OfferModel { Name = window.OfferName, Price = window.Price };
        offer.Tokens.Add(window.TokenId, window.Quantity);
        tab.PlaceInFirstGap(offer);
        tab.Offers.Add(offer);
        GoTo(tab, offer);
        _page = "Look";
        Rebuild();
    }
}

internal sealed class TokenOfferWindow : FormWindow
{
    private readonly TextBox _name;
    private readonly TextBox _token;
    private readonly TextBox _quantity;
    private readonly TextBox _price;

    public TokenOfferWindow()
        : base("Token offer", "Add offer", 420, 375)
    {
        _name = Ui.TextField(Form, "Offer name", "", _ => { });
        _token = Ui.TextField(Form, "Registered token ID", "", _ => { });
        _quantity = Ui.TextField(Form, "Quantity", "1", _ => { });
        _price = Ui.TextField(Form, "Price in TarCoins", "100", _ => { });
    }

    public string OfferName => _name.Text.Trim();
    public string TokenId => _token.Text.Trim();
    public int Quantity => int.Parse(_quantity.Text);
    public int Price => int.Parse(_price.Text);

    protected override string? Problem()
    {
        if (OfferName.Length == 0)
        {
            return "Enter an offer name.";
        }
        if (TokenId.Length is 0 or > 64)
        {
            return "Enter the token ID registered by the mod.";
        }
        if (!int.TryParse(_quantity.Text, out int quantity) || quantity <= 0 || !int.TryParse(_price.Text, out int price) || price <= 0)
        {
            return "Enter a positive whole number for quantity and price.";
        }
        return null;
    }
}
