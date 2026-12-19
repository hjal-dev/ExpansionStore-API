using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace ExampleApiSales;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class SalesAndCodes(StoreApi store, ISptLogger<SalesAndCodes> logger) : IOnLoad
{
    private const string AddonId = "example-sales";

    // Use the ID from addon.json and the offer ID shown in Studio.
    private const string AppAddonId = "my-app-addon";
    private const string AppCardId = "0123456789abcdef01234567";

    private const string Salewa = "544fb45d4bdc2dee738b4568";
    private const string M855 = "54527a984bdc2d4e668b4567";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string pictures = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "", "pictures");

        StoreAddon addon = new StoreAddon(AddonId, "Sales and Codes", "Example", "1.0.0");
        StoreTab tab = addon.AddTab("sales", "Sales and Codes");
        tab.Icon = Path.Combine(pictures, "icon.png");

        StoreCard medkits = tab.AddCard("medkits", "Medkit box", 200);
        medkits.Picture = Path.Combine(pictures, "camo-sand.png");
        medkits.AddItem(Salewa, 10);

        StoreTab ammoTab = tab.AddSubTab("ammo", "Ammo");
        StoreCard ammo = ammoTab.AddCard("ammo", "Ammo crate", 300);
        ammo.Picture = Path.Combine(pictures, "camo-grey.png");
        ammo.AddItem(M855, 300);

        store.Register(addon);

        // StartSale replaces the existing sale for the same scope.
        store.StartSale(AddonId, 25, TimeSpan.FromDays(3));

        // The largest applicable sale wins.
        store.StartSale(AddonId, 40, TimeSpan.FromHours(6), "ammo");

        // A code discounts the next purchase once per profile.
        // maxUses counts all players together (0 means no limit). Codes are not case sensitive.
        store.AddCode("WELCOME10", 10);
        store.AddCode("LAUNCH50", 50, 100, DateTime.UtcNow.AddDays(7));

        // They return false when that add-on or card isn't installed, so check before relying on them.
        if (!store.SetPrice(AppAddonId, AppCardId, 99))
        {
            logger.Info("[SalesAndCodes] the app-made add-on '" + AppAddonId + "' isn't installed, nothing to change");
        }

        return Task.CompletedTask;
    }
}
