using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;

namespace ExampleApiEvents;

// Coffee purchases award stamps. VIP owners get two. Three stamps unlock the reward.
// Register during PostLoad, before the store builds its pages.
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class LoyaltyClub(StoreApi store, ISptLogger<LoyaltyClub> logger) : IOnLoad
{
    // The add-on id must be unique and only use a-z, 0-9 and dashes.
    private const string AddonId = "example-loyalty-club";

    // Token ids are shared by every mod, so put your mod's name in front.
    private const string Stamp = "example-loyalty-stamp";

    private const string Salewa = "544fb45d4bdc2dee738b4568";
    private const string Afak = "60098ad7c2240c0fe85c570a";
    private const string WoodlandTop = "5d1f623386f7744bcd135833";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        // This token appears in the Tokens window.
        store.AddToken(
            Stamp,
            "Loyalty stamp",
            "Buy coffee to collect stamps. Three stamps get you a free AFAK.",
            Path.Combine(pictures, "icon.png")
        );

        StoreAddon addon = new StoreAddon(AddonId, "Loyalty Club", "Example", "1.0.0");
        StoreTab tab = addon.AddTab("club", "Loyalty Club");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard coffee = tab.AddCard("coffee", "Coffee (Salewa)", 30);
        coffee.Picture = Path.Combine(pictures, "camo-sand.png");
        coffee.Description = "Every purchase gives you a loyalty stamp.";
        coffee.AddItem(Salewa);

        StoreCard vip = tab.AddCard("vip", "VIP membership", 500);
        vip.Picture = Path.Combine(pictures, "camo-grey.png");
        vip.Description = "VIP members get two stamps per coffee.";
        vip.BuyOnce = true;
        vip.AddCustomization(WoodlandTop);

        // Hide the reward from sale and grant it with GrantCard.
        StoreCard reward = tab.AddCard("reward", "Loyalty reward", 1);
        reward.Picture = Path.Combine(pictures, "camo-wide.png");
        reward.AddItem(Afak);

        store.Register(addon);
        store.HideCard(AddonId, "reward");

        // OnPurchased fires after persistence, including GrantCard with purchase.Free set.
        store.OnPurchased += OnPurchased;
        return Task.CompletedTask;
    }

    private void OnPurchased(MongoId sessionId, StorePurchase purchase)
    {
        if (purchase.AddonId != AddonId || purchase.CardId != "coffee")
        {
            return;
        }

        int stamps = store.Owns(sessionId, AddonId, "vip") ? 2 : 1;

        // Derive the stamp request ID from the purchase ID so retries are idempotent.
        CardResult given = store.GiveTokens(sessionId, Stamp, stamps, "stamp-" + purchase.RequestId);
        if (!given.Ok)
        {
            logger.Warning("[LoyaltyClub] couldn't give a stamp: " + given.Message);
            return;
        }

        if (store.GetTokens(sessionId, Stamp) < 3)
        {
            return;
        }

        CardResult used = store.UseToken(sessionId, Stamp, 3, "reward-" + purchase.RequestId);
        if (!used.Ok)
        {
            return;
        }

        CardResult reward = store.GrantCard(sessionId, AddonId, "reward", "Loyalty Club reward", "reward-" + purchase.RequestId);
        logger.Info("[LoyaltyClub] reward for " + sessionId + ": " + (reward.Ok ? "given" : reward.Message));

        List<string> owned = store.GetOwnedCards(sessionId, AddonId);
        logger.Info("[LoyaltyClub] " + sessionId + " owns: " + string.Join(", ", owned));
    }
}
