using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;

namespace ExpansionStore.Api;

public class StorePlayer
{
    public StorePlayer(MongoId sessionId, SptProfile profile, int level, int prestige)
    {
        SessionId = sessionId;
        Profile = profile;
        Level = level;
        Prestige = prestige;
    }

    public MongoId SessionId { get; }

    public SptProfile Profile { get; }

    public int Level { get; }

    public int Prestige { get; }
}

public class StorePurchase
{
    public string OfferId { get; set; } = "";

    public string AddonId { get; set; } = "";

    public string CardId { get; set; } = "";

    public string Name { get; set; } = "";

    public int Price { get; set; }

    public bool Free { get; set; }

    public string Reason { get; set; } = "";

    public string RequestId { get; set; } = "";
}

public class CardResult
{
    public bool Ok { get; set; }

    public bool Repeated { get; set; }

    public string Error { get; set; } = "";

    public string Message { get; set; } = "";
}

public class TokenKind
{
    public TokenKind(string id, string name, string description, string icon)
    {
        Id = id ?? "";
        Name = name ?? "";
        Description = description ?? "";
        Icon = icon ?? "";
    }

    public string Id { get; }

    public string Name { get; }

    public string Description { get; }

    public string Icon { get; }

    public string ModId { get; internal set; } = "";
}

public class StoreSale
{
    public StoreSale(string addonId, string tabId, int percent, DateTime ends)
    {
        AddonId = addonId;
        TabId = tabId;
        Percent = percent;
        Ends = ends;
    }

    public string AddonId { get; }

    public string TabId { get; }

    public int Percent { get; }

    public DateTime Ends { get; }
}

public class DiscountCode
{
    public DiscountCode(string code, int percent, int maxUses, DateTime? until)
    {
        Code = code;
        Percent = percent;
        MaxUses = maxUses;
        Until = until;
    }

    public string Code { get; }

    public int Percent { get; }

    public int MaxUses { get; }

    public DateTime? Until { get; }
}

public interface IStoreBackend
{
    bool Owns(MongoId sessionId, string offerId);

    List<string> GetOwnedOffers(MongoId sessionId);

    CardResult GrantCard(MongoId sessionId, string offerId, string reason, string requestId);

    Dictionary<string, int> GetTokens(MongoId sessionId);

    CardResult ChangeTokens(MongoId sessionId, string tokenId, int change, string requestId);

    string? FindOfferId(string addonId, string cardId);

    List<string> FindAddonOffers(string addonId);
}

public class TraderUnlock
{
    public string TraderId { get; set; } = "";
    public string OfferId { get; set; } = "";
    public string ItemId { get; set; } = "";
    public bool HideOnFlea { get; set; } = true;
}
