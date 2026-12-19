using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;

namespace ExampleDailyStore;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class DailyStore(StoreApi store) : IOnLoad
{
    private const string AddonId = "example-daily-store";
    private const string Salewa = "544fb45d4bdc2dee738b4568";
    private const int DailyBonus = 25;
    private const int FullPrice = 60;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        RewardKind lucky = new RewardKind("dailystore.lucky", "Lucky Envelope", GiveLuckyTarCoins);
        lucky.Description = "Pays back a random number of TarCoins.";
        store.AddReward(lucky);

        string modFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        string pictures = Path.Combine(modFolder, "pictures");

        StoreAddon addon = new StoreAddon(AddonId, "Daily Store", "Example", "1.0.0");
        addon.Description = "A daily bonus, a daily price and a card that pays TarCoins.";

        StoreTab tab = addon.AddTab("daily", "Daily Store");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard deal = tab.AddCard("deal", "Deal of the day", FullPrice);
        deal.Subtitle = "A new price every day";
        deal.Picture = Path.Combine(pictures, "camo-sand.png");
        deal.AddItem(Salewa, 1);

        StoreCard envelope = tab.AddCard("envelope", "Lucky envelope", 50);
        envelope.Subtitle = "Pays back 10 to 90 TarCoins";
        envelope.Picture = Path.Combine(pictures, "camo-grey.png");
        envelope.AddReward("dailystore.lucky");

        store.Register(addon);
        SetPriceOfTheDay();
        return Task.CompletedTask;
    }

    public void OnGameStart(MongoId sessionId)
    {
        SetPriceOfTheDay();

        string requestId = "bonus-" + DateTime.Today.ToString("yyyy-MM-dd");
        store.GiveTarCoins(sessionId, AddonId, DailyBonus, "Daily bonus", requestId);
    }

    private void SetPriceOfTheDay()
    {
        int discount = DateTime.Today.DayOfYear % 5 * 10;
        store.SetPrice(AddonId, "deal", FullPrice - discount, FullPrice);
    }

    private static void GiveLuckyTarCoins(OfferContext offer)
    {
        offer.GiveTarCoins(Random.Shared.Next(10, 91));
    }
}
