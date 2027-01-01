using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums.Hideout;

namespace ExpansionStore.Api;

public class StoreCard
{
    private readonly StoreAddon _addon;
    private string _size = CardSize.Square;

    internal StoreCard(StoreAddon addon, string id, string name, int price)
    {
        _addon = addon;
        Id = id;
        Name = name;
        Price = price;
    }

    public string Id { get; }

    public string OfferId
    {
        get { return StoreIds.Card(_addon.Id, Id); }
    }

    public string Name { get; set; }

    public int Price { get; set; }

    public int OldPrice { get; set; }

    public string Subtitle { get; set; } = "";

    public string Label { get; set; } = "";

    public string Description { get; set; } = "";

    public string Size
    {
        get { return _size; }
        set
        {
            if (CardSize.IsKnown(value))
            {
                _size = value;
            }
            else
            {
                _addon.AddProblem("card '" + Id + "' has the unknown size '" + value + "', use CardSize");
            }
        }
    }

    public string Tag { get; set; } = "";

    public bool BuyOnce { get; set; }

    public bool IsFeature { get; private set; }

    public bool CanGoOnRandomSale { get; private set; }

    public string Picture { get; set; } = "";

    public string ProductPicture { get; set; } = "";

    public string PurchasePicture { get; set; } = "";

    public string ProductTint { get; set; } = "";

    public string MovingPicture { get; set; } = "";

    public bool MovingPictureRepeats { get; set; }

    public List<string> MorePictures { get; } = new List<string>();

    public List<string> BearVoicePreviews { get; } = new List<string>();

    public List<string> UsecVoicePreviews { get; } = new List<string>();

    public List<CardItem> Items { get; } = new List<CardItem>();

    public List<Item> Build { get; } = new List<Item>();

    public string PresetId { get; private set; } = "";

    public int UpgradeKitArea { get; private set; } = -1;

    public int UpgradeKitLevel { get; private set; }

    public string CraftKitRecipe { get; private set; } = "";

    public List<string> Customizations { get; } = new List<string>();

    public Dictionary<string, int> Tokens { get; } = new Dictionary<string, int>();

    public int StashLines { get; private set; }

    public string GiftCode { get; private set; } = "";

    public List<string> CoveredOffers { get; } = new List<string>();

    public List<CustomUse> CustomRewards { get; } = new List<CustomUse>();

    public List<TraderUnlock> TraderUnlocks { get; } = new List<TraderUnlock>();

    public int MinLevel { get; private set; }

    public int BelowLevel { get; private set; }

    public int Prestige { get; private set; }

    public Dictionary<string, int> Traders { get; } = new Dictionary<string, int>();

    public List<string> NeededOffers { get; } = new List<string>();

    public List<CustomUse> CustomLocks { get; } = new List<CustomUse>();

    public int PerPlayerLimit { get; private set; }

    public TimeSpan CooldownTime { get; private set; }

    public int Stock { get; private set; }

    public DateTime? From { get; private set; }

    public DateTime? Until { get; private set; }

    public Func<StorePlayer, int>? PriceFor { get; set; }

    public Dictionary<string, string> Names { get; } = new Dictionary<string, string>();

    public Dictionary<string, string> Subtitles { get; } = new Dictionary<string, string>();

    public Dictionary<string, string> Descriptions { get; } = new Dictionary<string, string>();

    public string AddonId
    {
        get { return _addon.Id; }
    }

    public StoreCard LimitPerPlayer(int count)
    {
        if (count < 1)
        {
            _addon.AddProblem("card '" + Id + "' has a per-player limit below 1");
            return this;
        }

        PerPlayerLimit = count;
        return this;
    }

    public StoreCard Cooldown(TimeSpan wait)
    {
        if (wait <= TimeSpan.Zero)
        {
            _addon.AddProblem("card '" + Id + "' has a cooldown of zero or less");
            return this;
        }

        CooldownTime = wait;
        return this;
    }

    public StoreCard GlobalStock(int count)
    {
        if (count < 1)
        {
            _addon.AddProblem("card '" + Id + "' has a stock below 1");
            return this;
        }

        Stock = count;
        return this;
    }

    public StoreCard AvailableFrom(DateTime time)
    {
        From = time.ToUniversalTime();
        return this;
    }

    public StoreCard AvailableUntil(DateTime time)
    {
        Until = time.ToUniversalTime();
        return this;
    }

    public StoreCard SetName(string language, string text)
    {
        Names[language] = text ?? "";
        return this;
    }

    public StoreCard SetSubtitle(string language, string text)
    {
        Subtitles[language] = text ?? "";
        return this;
    }

    public StoreCard SetDescription(string language, string text)
    {
        Descriptions[language] = text ?? "";
        return this;
    }

    public StoreCard AllowRandomSales()
    {
        CanGoOnRandomSale = true;
        return this;
    }

    public StoreCard UnlocksFeature()
    {
        IsFeature = true;
        BuyOnce = true;
        return this;
    }

    public StoreCard AddItem(string itemId, int count = 1)
    {
        Items.Add(new CardItem(itemId, count));
        return this;
    }

    public StoreCard AddUpgradeKit(HideoutAreas area, int level)
    {
        UpgradeKitArea = (int)area;
        UpgradeKitLevel = level;
        return this;
    }

    public StoreCard AddCraftKit(string recipeId)
    {
        CraftKitRecipe = recipeId;
        return this;
    }

    public StoreCard AddWeaponPreset(string presetId)
    {
        if (PresetId.Length > 0 || Build.Count > 0)
        {
            _addon.AddProblem("card '" + Id + "' can hold only one weapon or build");
            return this;
        }

        PresetId = presetId;
        return this;
    }

    public StoreCard AddBuild(List<Item> items)
    {
        if (PresetId.Length > 0 || Build.Count > 0)
        {
            _addon.AddProblem("card '" + Id + "' can hold only one weapon or build");
            return this;
        }

        Build.AddRange(items);
        return this;
    }

    public StoreCard AddCustomization(string customizationId)
    {
        Customizations.Add(customizationId);
        return this;
    }

    public StoreCard AddToken(string token, int count = 1)
    {
        Tokens.TryGetValue(token, out int had);
        Tokens[token] = had + count;
        return this;
    }

    public StoreCard UnlockTraderOffer(string traderId, string offerId, bool hideOnFlea = true)
    {
        TraderUnlocks.Add(
            new TraderUnlock
            {
                TraderId = traderId,
                OfferId = offerId,
                HideOnFlea = hideOnFlea,
            }
        );
        BuyOnce = true;
        return this;
    }

    public StoreCard UnlockTraderItem(string traderId, string itemId, bool hideOnFlea = true)
    {
        TraderUnlocks.Add(
            new TraderUnlock
            {
                TraderId = traderId,
                ItemId = itemId,
                HideOnFlea = hideOnFlea,
            }
        );
        BuyOnce = true;
        return this;
    }

    public StoreCard AddStashLines(int lines)
    {
        StashLines += lines;
        return this;
    }

    public StoreCard AddGiftCode(string giftCode)
    {
        GiftCode = giftCode;
        return this;
    }

    public StoreCard AlsoOwns(StoreCard card)
    {
        CoveredOffers.Add(card.OfferId);
        return this;
    }

    public StoreCard AddReward(string rewardId, Dictionary<string, object>? values = null)
    {
        CustomRewards.Add(new CustomUse(rewardId, values));
        return this;
    }

    public StoreCard RequireLevel(int level)
    {
        MinLevel = level;
        return this;
    }

    public StoreCard OnlyBelowLevel(int level)
    {
        BelowLevel = level;
        return this;
    }

    public StoreCard RequirePrestige(int prestige)
    {
        Prestige = prestige;
        return this;
    }

    public StoreCard RequireTrader(string traderId, int loyaltyLevel)
    {
        Traders[traderId] = loyaltyLevel;
        return this;
    }

    public StoreCard RequireCard(StoreCard card)
    {
        NeededOffers.Add(card.OfferId);
        return this;
    }

    public StoreCard AddLock(string lockId, Dictionary<string, object>? values = null)
    {
        CustomLocks.Add(new CustomUse(lockId, values));
        return this;
    }
}

public class CardItem
{
    public CardItem(string itemId, int count)
    {
        ItemId = itemId;
        Count = count;
    }

    public string ItemId { get; }

    public int Count { get; }
}

public class CustomUse
{
    public CustomUse(string id, Dictionary<string, object>? values)
    {
        Id = id;
        Values = values ?? new Dictionary<string, object>();
    }

    public string Id { get; }

    public Dictionary<string, object> Values { get; }
}
