namespace ExpansionStore.App.Data;

public class CheckResult
{
    public CheckResult(bool isError, string text, TabModel? tab, OfferModel? offer)
    {
        IsError = isError;
        Text = text;
        Tab = tab;
        Offer = offer;
    }

    public bool IsError { get; }
    public string Text { get; }
    public TabModel? Tab { get; }
    public OfferModel? Offer { get; }
}
