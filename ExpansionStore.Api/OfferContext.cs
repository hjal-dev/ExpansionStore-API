using System.Globalization;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;

namespace ExpansionStore.Api;

public class OfferContext
{
    public OfferContext(MongoId sessionId, SptProfile profile, string offerId, string offerName, JsonElement? data)
    {
        SessionId = sessionId;
        Profile = profile;
        OfferId = offerId;
        OfferName = offerName;
        Data = data;
    }

    public MongoId SessionId { get; }

    public SptProfile Profile { get; }

    public string OfferId { get; }

    public string OfferName { get; }

    public JsonElement? Data { get; }

    public long TarCoinsGiven { get; private set; }

    public void GiveTarCoins(int amount)
    {
        if (amount < 1 || amount > 1000000)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be between 1 and 1000000");
        }

        TarCoinsGiven += amount;
    }

    public string GetText(string fieldId)
    {
        if (!TryGet(fieldId, out JsonElement value))
        {
            return "";
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }

        return value.GetRawText();
    }

    public double GetNumber(string fieldId)
    {
        if (!TryGet(fieldId, out JsonElement value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number))
        {
            return number;
        }

        if (
            value.ValueKind == JsonValueKind.String
            && double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
        )
        {
            return parsed;
        }

        return 0;
    }

    public bool GetToggle(string fieldId)
    {
        return TryGet(fieldId, out JsonElement value) && value.ValueKind == JsonValueKind.True;
    }

    private bool TryGet(string fieldId, out JsonElement value)
    {
        value = default;
        return Data.HasValue && Data.Value.ValueKind == JsonValueKind.Object && Data.Value.TryGetProperty(fieldId, out value);
    }
}
